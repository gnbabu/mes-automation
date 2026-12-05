using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TestDataManagementController : ControllerBase
    {
        private readonly TestDataService _service;
        private readonly ITestDataRepository _repository;
        private readonly ILogger<TestDataManagementController> _logger;

        public TestDataManagementController(
            TestDataService service,
            ITestDataRepository repository,
            ILogger<TestDataManagementController> logger)
        {
            _service = service;
            _repository = repository;
            _logger = logger;
        }

        /// <summary>
        /// Gets the test cases available to the logged-in user
        /// for the selected environment.
        /// </summary>
        [HttpGet("my-test-cases")]
        public async Task<IActionResult> GetMyTestCases(
            [FromQuery] int environmentId)
        {
            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (environmentId <= 0)
            {
                return BadRequest("EnvironmentId is required.");
            }

            try
            {
                var testCases =
                    await _service.GetMyTestCasesAsyncV2(
                        userId.Value,
                        environmentId
                    );

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading assigned test cases for UserId {UserId}, EnvironmentId {EnvironmentId}",
                    userId.Value,
                    environmentId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading assigned test cases."
                );
            }
        }

        /// <summary>
        /// Gets the reflected TestDataModel schema for the selected
        /// test case assignment.
        /// </summary>
        [HttpGet("schema")]
        public async Task<IActionResult> GetSchema(
            [FromQuery] int testCaseAssignmentId)
        {
            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId is required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment
                    );

                if (schema == null)
                {
                    return NoContent();
                }

                return Ok(schema);
            }
            catch (Exception ex) when (
                ex is FileNotFoundException ||
                ex is TypeLoadException ||
                ex is TestDataValidationException ||
                ex is ArgumentException)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error reading test data schema for TestCaseAssignmentId {TestCaseAssignmentId}",
                    testCaseAssignmentId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while reading the test data model."
                );
            }
        }

        [HttpGet("data")]
        public async Task<IActionResult> GetData(
            [FromQuery] int testCaseAssignmentId,
            [FromQuery] int environmentId,
            [FromQuery] int? sourceTestCaseId = null,
            [FromQuery] int? sourceReleaseId = null)
        {
            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId is required."
                );
            }

            if (environmentId <= 0)
            {
                return BadRequest(
                    "EnvironmentId is required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        "This test case is not assigned to you."
                    );
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment
                    );

                if (schema == null)
                {
                    return NoContent();
                }

                var copyingFromTestCase =
                    sourceTestCaseId.HasValue &&
                    sourceTestCaseId.Value > 0;

                TestDataDocumentView data;

                if (copyingFromTestCase)
                {
                    if (!sourceReleaseId.HasValue ||
                        sourceReleaseId.Value <= 0)
                    {
                        return BadRequest(
                            "Source release is required when copying from another test case."
                        );
                    }

                    data =
                        await _service.GetDataFromTestCaseAsyncV2(
                            sourceTestCaseId.Value,
                            sourceReleaseId.Value,
                            schema,
                            userId.Value,
                            environmentId
                        );
                }
                else
                {
                    data =
                        await _service.GetDataAsyncV2(
                            assignment,
                            schema,
                            userId.Value,
                            environmentId
                        );
                }

                return Ok(data);
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test data for TestCaseAssignmentId {TestCaseAssignmentId}",
                    testCaseAssignmentId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading test data."
                );
            }
        }

        [HttpPut("section")]
        public async Task<IActionResult> SaveSection([FromBody] TestDataSectionSaveRequest request)
        {
            if (User.IsInRole("Viewer"))
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    "Viewers have read-only access and cannot save test data."
                );
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (request == null ||
                request.AssignmentTestCaseId <= 0 ||
                request.EnvironmentId <= 0 ||
                request.SectionId <= 0)
            {
                return BadRequest(
                    "Test case, environment and section are required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.AssignmentTestCaseId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        "This test case is not assigned to you."
                    );
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment
                    );

                if (schema == null)
                {
                    return BadRequest(
                        "This test case has no test data model."
                    );
                }

                var section =
                    schema.Sections.FirstOrDefault(
                        section =>
                            section.SectionId ==
                            request.SectionId
                    );

                if (section == null)
                {
                    return BadRequest(
                        "That section is not part of this test case's data model."
                    );
                }

                var (result, savedRows) =
                    await _service.SaveSectionAsyncV2(
                        assignment,
                        schema,
                        section,
                        request.Rows,
                        userId.Value,
                        request.EnvironmentId,
                        request.ExpectedVersion
                    );

                return Ok(result);
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (TestDataConflictException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error saving test data for TestCaseAssignmentId {TestCaseAssignmentId}, SectionId {SectionId}",
                    request.AssignmentTestCaseId,
                    request.SectionId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while saving test data."
                );
            }
        }

        [HttpGet("document")]
        public async Task<IActionResult> GetDocument(
    [FromQuery] int testCaseAssignmentId,
    [FromQuery] int environmentId)
        {
            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId is required."
                );
            }

            if (environmentId <= 0)
            {
                return BadRequest(
                    "EnvironmentId is required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        "This test case is not assigned to you."
                    );
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment
                    );

                if (schema == null)
                {
                    return NoContent();
                }

                var document =
                    await _service.GetEffectiveDocumentAsyncV2(
                        assignment,
                        schema,
                        userId.Value,
                        environmentId
                    );

                return Ok(document);
            }
            catch (TestDataValidationException ex)
            {
                return UnprocessableEntity(
                    ex.Message
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test data document for TestCaseAssignmentId {TestCaseAssignmentId}, EnvironmentId {EnvironmentId}",
                    testCaseAssignmentId,
                    environmentId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading the test data document."
                );
            }
        }

        [HttpPut("document")]
        [RequestSizeLimit(TestDataJsonValidator.MaxBytes * 2)]
        public async Task<IActionResult> SaveDocument(
    [FromBody] TestDataJsonSaveRequest request)
        {
            if (User.IsInRole("Viewer"))
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    "Viewers have read-only access and cannot save test data."
                );
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (request == null ||
                request.AssignmentTestCaseId <= 0 ||
                request.EnvironmentId <= 0)
            {
                return BadRequest(
                    "Test case and environment are required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.AssignmentTestCaseId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        "This test case is not assigned to you."
                    );
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment
                    );

                if (schema == null)
                {
                    return BadRequest(
                        "This test case has no test data model."
                    );
                }

                var (result, conversions, sections) =
                    await _service.SaveJsonAsyncV2(
                        assignment,
                        schema,
                        request.Json,
                        request.SectionName,
                        userId.Value,
                        request.EnvironmentId,
                        request.ExpectedVersion
                    );

                return Ok(new
                {
                    result.TestCaseDataId,
                    result.Version,
                    Conversions = conversions,
                    Sections = sections
                });
            }
            catch (TestDataJsonValidationException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    errors = ex.Errors
                });
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    errors = new[]
                    {
                ex.Message
            }
                });
            }
            catch (TestDataConflictException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error saving test data JSON for TestCaseAssignmentId {TestCaseAssignmentId}",
                    request.AssignmentTestCaseId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while saving test data."
                );
            }
        }

        [HttpPost("reset")]
        public async Task<IActionResult> Reset(
    [FromBody] TestDataResetRequest request)
        {
            if (User.IsInRole("Viewer"))
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    "Viewers have read-only access and cannot change test data."
                );
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (request == null ||
                request.AssignmentTestCaseId <= 0 ||
                request.EnvironmentId <= 0)
            {
                return BadRequest(
                    "Test case and environment are required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.AssignmentTestCaseId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        "This test case is not assigned to you."
                    );
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment
                    );

                if (schema == null)
                {
                    return BadRequest(
                        "This test case has no test data model."
                    );
                }

                var (result, sections) =
                    await _service.ResetAsyncV2(
                        assignment,
                        schema,
                        request.SectionName,
                        userId.Value,
                        request.EnvironmentId,
                        request.ExpectedVersion
                    );

                return Ok(new
                {
                    Version = result?.Version,
                    Sections = sections
                });
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (TestDataConflictException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error resetting test data for TestCaseAssignmentId {TestCaseAssignmentId}",
                    request.AssignmentTestCaseId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while resetting test data."
                );
            }
        }

        [HttpGet("runtime")]
        public async Task<IActionResult> GetRuntimeData([FromQuery] int testCaseAssignmentId)
        {
            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId is required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                /*
                 * Normal logged-in users can only access
                 * their own assigned test cases.
                 *
                 * TestRunner is allowed to retrieve runtime
                 * data for the assignment being executed.
                 */
                var userId = this.GetAuditUserId();

                var isTestRunner =
                    userId == null &&
                    User.Identity?.Name == "TestRunner";

                if (!isTestRunner)
                {
                    if (userId == null)
                    {
                        return Unauthorized();
                    }

                    if (assignment.AssignedUserId != userId.Value)
                    {
                        return StatusCode(
                            StatusCodes.Status403Forbidden,
                            "This test case is not assigned to you."
                        );
                    }
                }

                var json =
                    await _service.GetRuntimeDocumentAsyncV2(
                        assignment
                    );

                return Content(
                    json,
                    "application/json"
                );
            }
            catch (TestDataValidationException ex)
            {
                return UnprocessableEntity(
                    ex.Message
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading runtime test data for TestCaseAssignmentId {TestCaseAssignmentId}",
                    testCaseAssignmentId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading runtime test data."
                );
            }
        }

        [HttpPost("copy-all")]
        public async Task<IActionResult> CopyAll([FromBody] TestDataCopyAllRequest request)
        {
            if (User.IsInRole("Viewer"))
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    "Viewers have read-only access and cannot change test data."
                );
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (request == null ||
                request.AssignmentTestCaseId <= 0 ||
                request.EnvironmentId <= 0)
            {
                return BadRequest(
                    "Test case and target environment are required."
                );
            }

            var fromEnvironment =
                request.FromEnvironmentId.HasValue &&
                request.FromEnvironmentId.Value > 0;

            var fromTestCase =
                request.FromTestCaseId.HasValue &&
                request.FromTestCaseId.Value > 0;

            // Exactly one source type must be supplied.
            if (fromEnvironment == fromTestCase)
            {
                return BadRequest(
                    "Choose either another environment or another test case to copy from."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.AssignmentTestCaseId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        "This test case is not assigned to you."
                    );
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment
                    );

                if (schema == null)
                {
                    return BadRequest(
                        "This test case has no test data model."
                    );
                }

                // COPY FROM ENVIRONMENT
                if (fromEnvironment)
                {
                    if (request.FromEnvironmentId!.Value ==
                        request.EnvironmentId)
                    {
                        return BadRequest(
                            "Choose a different environment to copy from."
                        );
                    }

                    var (result, copiedSections) =
                        await _service.CopyAllFromEnvironmentAsyncV2(
                            assignment,
                            schema,
                            request.FromEnvironmentId.Value,
                            request.EnvironmentId,
                            userId.Value,
                            request.ExpectedVersion
                        );

                    return Ok(new
                    {
                        result.TestCaseDataId,
                        result.Version,
                        CopiedSections = copiedSections
                    });
                }

                // COPY FROM TEST CASE
                if (!request.FromReleaseId.HasValue ||
                    request.FromReleaseId.Value <= 0)
                {
                    return BadRequest(
                        "Source release is required when copying from another test case."
                    );
                }

                var (testCaseResult, testCaseCopiedSections) =
                    await _service.CopyAllFromTestCaseAsyncV2(
                        assignment,
                        schema,
                        request.FromTestCaseId!.Value,
                        request.FromReleaseId.Value,
                        request.EnvironmentId,
                        userId.Value,
                        request.ExpectedVersion
                    );

                return Ok(new
                {
                    testCaseResult.TestCaseDataId,
                    testCaseResult.Version,
                    CopiedSections = testCaseCopiedSections
                });
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (TestDataConflictException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error copying test data for TestCaseAssignmentId {TestCaseAssignmentId}",
                    request.AssignmentTestCaseId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while copying test data."
                );
            }
        }

        [HttpGet("copy-sources")]
        public async Task<IActionResult> GetCopySources(
            [FromQuery] int testCaseAssignmentId,
            [FromQuery] int environmentId)
        {
            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId is required."
                );
            }

            if (environmentId <= 0)
            {
                return BadRequest(
                    "EnvironmentId is required."
                );
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId
                    );

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found."
                    );
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        "This test case is not assigned to you."
                    );
                }

                var copySources =
                    await _repository.GetCopySourcesAsyncV2(
                        assignment.TestCaseId,
                        assignment.ReleaseId,
                        environmentId,
                        userId.Value
                    );

                return Ok(copySources);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading copy sources for TestCaseAssignmentId {TestCaseAssignmentId}, EnvironmentId {EnvironmentId}",
                    testCaseAssignmentId,
                    environmentId
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading copy sources."
                );
            }
        }



    }
}