using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.Json;
using System.Text.Json.Nodes;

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

        private readonly ITestDataPoolRepository _poolRepository;

        public TestDataManagementController(
            TestDataService service,
            ITestDataRepository repository,
            ITestDataPoolRepository poolRepository,
            ILogger<TestDataManagementController> logger)
        {
            _service = service;
            _repository = repository;
            _logger = logger;
            _poolRepository = poolRepository;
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
        public async Task<IActionResult> GetRuntimeData(
            [FromQuery] int testCaseAssignmentId,
            [FromQuery] int? executionId = null,
            [FromQuery] string? scenarioPath = null)
        {
            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId is required.");
            }

            if (executionId.HasValue && executionId.Value <= 0)
            {
                return BadRequest(
                    "ExecutionId must be greater than zero.");
            }

            scenarioPath = string.IsNullOrWhiteSpace(scenarioPath)
                ? null
                : scenarioPath.Trim();

            /*
             * Pool-aware requests require both
             * ExecutionId and ScenarioPath.
             */
            var hasExecutionId = executionId.HasValue;
            var hasScenarioPath = scenarioPath != null;

            if (hasExecutionId != hasScenarioPath)
            {
                return BadRequest(
                    "ExecutionId and ScenarioPath must be supplied together.");
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                /*
                 * Preserve existing authorization.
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
                        return Forbid();
                    }
                }

                /*
                 * Validate pool-aware execution requests.
                 *
                 * Only the authenticated TestRunner service
                 * may request execution-specific pool data.
                 */
                if (hasExecutionId && hasScenarioPath)
                {
                    if (!isTestRunner)
                    {
                        return Forbid();
                    }

                    var isValidExecution =
                        await _poolRepository.ValidateExecutionAsync(
                            executionId!.Value,
                            testCaseAssignmentId,
                            assignment.EnvironmentId);

                    if (!isValidExecution)
                    {
                        return UnprocessableEntity(
                            "Execution is not valid for Test Data Pool resolution.");
                    }
                }

                /*
                 * Existing runtime document retrieval.
                 *
                 * No pool reservation or JSON replacement yet.
                 */
                string json;

                if (hasExecutionId && hasScenarioPath)
                {
                    /*
                     * Execution validation has already
                     * succeeded earlier in this method.
                     */
                    var schema =
                        await _service.GetSchemaAsyncV2(
                            assignment);

                    if (schema == null)
                    {
                        return UnprocessableEntity(
                            "The test case has no test data model.");
                    }

                    json =
                        await _service.GetRuntimeDocumentAsyncV2(
                            assignment,
                            schema,
                            executionId!.Value,
                            scenarioPath!);
                }
                else
                {
                    /*
                     * Preserve existing runtime behavior.
                     */
                    json =
                        await _service.GetRuntimeDocumentAsyncV2(
                            assignment);
                }

                return Content(
                    json,
                    "application/json");
            }
            catch (SqlException ex) when (
                ex.Number == 50001 ||
                ex.Number == 50002)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (TestDataValidationException ex)
            {
                return UnprocessableEntity(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading runtime test data. " +
                    "TestCaseAssignmentId={TestCaseAssignmentId}, " +
                    "ExecutionId={ExecutionId}, " +
                    "ScenarioPath={ScenarioPath}",
                    testCaseAssignmentId,
                    executionId,
                    scenarioPath);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading runtime test data.");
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

        [HttpPost("pools/upload")]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<IActionResult> UploadPool(
    [FromForm] TestDataPoolUploadRequest request)
        {
            if (User.IsInRole("Viewer"))
            {
                return Forbid();
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (request.TestCaseAssignmentId <= 0 ||
                request.EnvironmentId <= 0 ||
                string.IsNullOrWhiteSpace(request.PoolCode) ||
                request.File == null ||
                request.File.Length == 0)
            {
                return BadRequest(
                    "Assignment, environment, pool and CSV file are required.");
            }

            if (request.File.Length > 10 * 1024 * 1024)
            {
                return BadRequest("CSV file exceeds the 10 MB limit.");
            }

            if (!string.Equals(
                Path.GetExtension(request.File.FileName),
                ".csv",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Only CSV files are supported.");
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.TestCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return Forbid();
                }

                if (assignment.EnvironmentId != request.EnvironmentId)
                {
                    return BadRequest(
                        "The selected environment does not match the assignment.");
                }

                var schema =
                    await _service.GetSchemaAsyncV2(assignment);

                if (schema == null)
                {
                    return BadRequest(
                        "The test case has no test data model.");
                }

                var poolFields = schema.Sections
                    .SelectMany(s => s.Fields)
                    .Where(f => string.Equals(
                        f.PoolCode,
                        request.PoolCode,
                        StringComparison.OrdinalIgnoreCase))
                    .GroupBy(
                        f => f.PoolFieldName,
                        StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                if (poolFields.Count == 0)
                {
                    return BadRequest(
                        "The requested pool is not declared in the test data model.");
                }

                var pool = await _poolRepository.GetPoolAsync(
                    request.EnvironmentId,
                    request.PoolCode);

                if (pool == null)
                {
                    return NotFound(
                        "The Test Data Pool has not been configured.");
                }

                await using var stream =
                    request.File.OpenReadStream();

                var recordsJson =
                    TestDataPoolCsvParser.Parse(
                        stream,
                        poolFields,
                        pool.RecordKeyField);

                var result =
                    await _poolRepository.ImportAsync(
                        pool.TestDataPoolId,
                        recordsJson,
                        userId.Value);

                var hasSkippedRecords = result.SkippedRecords > 0;

                return Ok(new
                {
                    Status = hasSkippedRecords
                        ? "CompletedWithWarnings"
                        : "Completed",

                    Success = true,

                    result.TestDataPoolId,

                    result.TotalRecords,

                    result.ImportedRecords,

                    result.SkippedRecords,

                    RejectedRecords = 0,

                    Message = hasSkippedRecords
                        ? "CSV processed successfully. Existing records were skipped."
                        : "CSV processed successfully."
                });
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Test Data Pool upload failed. AssignmentId={AssignmentId}, PoolCode={PoolCode}",
                    request.TestCaseAssignmentId,
                    request.PoolCode);

                return StatusCode(
                    500,
                    "Failed to upload Test Data Pool records.");
            }
        }

        [HttpGet("pools/{poolId:int}/status")]
        public async Task<IActionResult> GetPoolStatus(
            int poolId,
            [FromQuery] int testCaseAssignmentId)
        {
            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            if (poolId <= 0 || testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "PoolId and TestCaseAssignmentId are required.");
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return Forbid();
                }

                var schema =
                    await _service.GetSchemaAsyncV2(assignment);

                if (schema == null)
                {
                    return NotFound(
                        "Test data schema not found.");
                }

                var status =
                    await _poolRepository.GetStatusAsync(
                        poolId,
                        assignment.EnvironmentId);

                if (status == null)
                {
                    return NotFound(
                        "Test Data Pool not found.");
                }

                var declaredPool = schema.Sections
                    .SelectMany(s => s.Fields)
                    .Any(f => string.Equals(
                        f.PoolCode,
                        status.PoolCode,
                        StringComparison.OrdinalIgnoreCase));

                if (!declaredPool)
                {
                    return NotFound(
                        "This pool is not available for the selected test case.");
                }

                return Ok(status);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve Test Data Pool status. PoolId={PoolId}",
                    poolId);

                return StatusCode(
                    500,
                    "Failed to retrieve Test Data Pool status.");
            }
        }

        [HttpGet("pools")]
        public async Task<IActionResult> GetPools(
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
                    "TestCaseAssignmentId is required.");
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return Forbid();
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment);

                if (schema == null)
                {
                    return Ok(Array.Empty<TestDataPoolStatus>());
                }

                /*
                 * Identify distinct pools declared by
                 * the selected TestDataModel.
                 */
                var declaredPoolCodes = schema.Sections
                    .SelectMany(section => section.Fields)
                    .Where(field =>
                        !string.IsNullOrWhiteSpace(field.PoolCode))
                    .Select(field => field.PoolCode!)
                    .ToHashSet(
                        StringComparer.OrdinalIgnoreCase);

                if (declaredPoolCodes.Count == 0)
                {
                    return Ok(Array.Empty<TestDataPoolStatus>());
                }

                /*
                 * Retrieve configured pools for the
                 * assignment's environment.
                 */
                var pools =
                    await _poolRepository.GetByEnvironmentAsync(
                        assignment.EnvironmentId);

                /*
                 * Return only pools declared by reflection.
                 */
                var result = pools
                    .Where(pool =>
                        declaredPoolCodes.Contains(pool.PoolCode))
                    .ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve Test Data Pools. TestCaseAssignmentId={TestCaseAssignmentId}",
                    testCaseAssignmentId);

                return StatusCode(
                    500,
                    "Failed to retrieve Test Data Pools.");
            }
        }

        [HttpGet("pools/configuration")]
        public async Task<IActionResult> GetPoolConfigurations(
    [FromQuery] int testCaseAssignmentId)
        {
            var userId = this.GetAuditUserId();

            if (userId == null)
                return Unauthorized();

            if (testCaseAssignmentId <= 0)
                return BadRequest(
                    "TestCaseAssignmentId is required.");

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                    return NotFound(
                        "Test case assignment not found.");

                if (assignment.AssignedUserId != userId.Value)
                    return Forbid();

                var configurations =
                    await _poolRepository.GetConfigurationsAsync(
                        testCaseAssignmentId,
                        assignment.EnvironmentId,
                        userId.Value);

                return Ok(configurations);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve pool configurations. AssignmentId={AssignmentId}",
                    testCaseAssignmentId);

                return StatusCode(
                    500,
                    "Failed to retrieve pool configurations.");
            }
        }

        [HttpPut("pools/configuration")]
        public async Task<IActionResult> SavePoolConfiguration(
    [FromBody] TestDataPoolConfigurationSaveRequest request)
        {
            if (User.IsInRole("Viewer"))
                return Forbid();

            var userId = this.GetAuditUserId();

            if (userId == null)
                return Unauthorized();

            if (request == null ||
                request.TestCaseAssignmentId <= 0 ||
                request.EnvironmentId <= 0 ||
                string.IsNullOrWhiteSpace(request.PoolCode) ||
                string.IsNullOrWhiteSpace(request.ScenarioPath))
            {
                return BadRequest(
                    "Assignment, environment, pool and scenario are required.");
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.TestCaseAssignmentId);

                if (assignment == null)
                    return NotFound(
                        "Test case assignment not found.");

                if (assignment.AssignedUserId != userId.Value)
                    return Forbid();

                if (assignment.EnvironmentId != request.EnvironmentId)
                {
                    return BadRequest(
                        "Environment does not match the assignment.");
                }

                var schema =
                    await _service.GetSchemaAsyncV2(assignment);

                if (schema == null)
                    return BadRequest(
                        "Test data schema not found.");

                /*
                 * Verify that the requested scenario and pool
                 * exist together in the reflected model.
                 */
                var validConfiguration = schema.Sections.Any(
                    section =>
                        string.Equals(
                            section.SectionName,
                            request.ScenarioPath,
                            StringComparison.OrdinalIgnoreCase)
                        &&
                        section.Fields.Any(field =>
                            string.Equals(
                                field.PoolCode,
                                request.PoolCode,
                                StringComparison.OrdinalIgnoreCase)));

                if (!validConfiguration)
                {
                    return BadRequest(
                        "The requested pool is not declared for this scenario.");
                }

                var result =
                    await _poolRepository.SaveConfigurationAsync(
                        request,
                        userId.Value);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to save pool configuration. AssignmentId={AssignmentId}",
                    request.TestCaseAssignmentId);

                return StatusCode(
                    500,
                    "Failed to save pool configuration.");
            }
        }

        [HttpPost("pools/{poolId:int}/records")]
        public async Task<IActionResult> CreatePoolRecord(
            [FromRoute] int poolId,
            [FromBody] TestDataPoolRecordSaveRequest request)
        {
            if (poolId <= 0 ||
                request == null ||
                request.TestCaseAssignmentId <= 0 ||
                string.IsNullOrWhiteSpace(request.DataJson))
            {
                return BadRequest(
                    "PoolId, TestCaseAssignmentId and DataJson are required.");
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            try
            {
                /*
                 * Resolve assignment.
                 */
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.TestCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return Forbid();
                }

                /*
                 * Resolve pool from the assignment environment.
                 */
                var pool =
                    await _poolRepository.GetStatusAsync(
                        poolId,
                        assignment.EnvironmentId);

                if (pool == null)
                {
                    return NotFound(
                        "Test Data Pool not found.");
                }

                /*
                 * Retrieve reflected model.
                 */
                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment);

                if (schema == null)
                {
                    return BadRequest(
                        "Test data schema not found.");
                }

                /*
                 * Identify fields declared for this pool.
                 */
                var fields = schema.Sections
                    .SelectMany(s => s.Fields)
                    .Where(f =>
                        string.Equals(
                            f.PoolCode,
                            pool.PoolCode,
                            StringComparison.OrdinalIgnoreCase))
                    .GroupBy(
                        f => f.PoolFieldName,
                        StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                if (fields.Count == 0)
                {
                    return BadRequest(
                        "The selected test case does not declare this pool.");
                }

                /*
                 * Validate JSON structure.
                 */
                JsonObject? document;

                try
                {
                    document =
                        JsonNode.Parse(request.DataJson) as JsonObject;
                }
                catch (JsonException)
                {
                    return BadRequest(
                        "DataJson must be a valid JSON object.");
                }

                if (document == null)
                {
                    return BadRequest(
                        "DataJson must be a JSON object.");
                }

                /*
                 * Validate required pool fields.
                 */
                foreach (var field in fields)
                {
                    var fieldName =
                        field.PoolFieldName ?? field.Name;

                    if (!document.ContainsKey(fieldName))
                    {
                        return BadRequest(
                            $"Missing pool field '{fieldName}'.");
                    }
                }

                /*
                 * Extract RecordKey.
                 */
                if (string.IsNullOrWhiteSpace(pool.RecordKeyField))
                {
                    return BadRequest(
                        "The pool does not have a RecordKeyField configured.");
                }

                var recordKey = TestDataPoolRecordValidator.Validate(
                                    request.DataJson,
                                    fields,
                                    pool.RecordKeyField);

                if (string.IsNullOrWhiteSpace(recordKey))
                {
                    return BadRequest(
                        $"Record key field '{pool.RecordKeyField}' is required.");
                }

                /*
                 * Insert record.
                 */
                var result =
                    await _poolRepository.InsertRecordAsync(
                        poolId,
                        recordKey,
                        document.ToJsonString(),
                        userId.Value);

                return Ok(result);
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to create Test Data Pool record. PoolId={PoolId}",
                    poolId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to create Test Data Pool record.");
            }
        }

        [HttpDelete("pools/{poolId:int}/records/{recordId:long}")]
        public async Task<IActionResult> DeletePoolRecord(
            [FromRoute] int poolId,
            [FromRoute] long recordId,
            [FromQuery] int testCaseAssignmentId)
        {
            if (poolId <= 0 ||
                recordId <= 0 ||
                testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "PoolId, RecordId and TestCaseAssignmentId are required.");
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return Forbid();
                }

                var pool =
                    await _poolRepository.GetStatusAsync(
                        poolId,
                        assignment.EnvironmentId);

                if (pool == null)
                {
                    return NotFound(
                        "Test Data Pool not found.");
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment);

                if (schema == null)
                {
                    return BadRequest(
                        "Test data schema not found.");
                }

                var isDeclared = schema.Sections
                    .SelectMany(section => section.Fields)
                    .Any(field =>
                        string.Equals(
                            field.PoolCode,
                            pool.PoolCode,
                            StringComparison.OrdinalIgnoreCase));

                if (!isDeclared)
                {
                    return BadRequest(
                        "The selected test case does not declare this pool.");
                }

                /*
                 * SQL performs the soft delete.
                 */
                var result =
                    await _poolRepository.DeleteRecordAsync(
                                poolId,
                                recordId,
                                userId.Value);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to delete Test Data Pool record. PoolId={PoolId}, RecordId={RecordId}",
                    poolId,
                    recordId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to delete Test Data Pool record.");
            }
        }

        [HttpPut("pools/{poolId:int}/records/{recordId:long}")]
        public async Task<IActionResult> UpdatePoolRecord(
            [FromRoute] int poolId,
            [FromRoute] long recordId,
            [FromBody] TestDataPoolRecordSaveRequest request)
        {
            if (poolId <= 0 ||
                recordId <= 0 ||
                request == null ||
                request.TestCaseAssignmentId <= 0 ||
                string.IsNullOrWhiteSpace(request.DataJson))
            {
                return BadRequest(
                    "PoolId, RecordId, TestCaseAssignmentId and DataJson are required.");
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        request.TestCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                if (assignment.AssignedUserId != userId.Value)
                {
                    return Forbid();
                }

                var pool =
                    await _poolRepository.GetStatusAsync(
                        poolId,
                        assignment.EnvironmentId);

                if (pool == null)
                {
                    return NotFound(
                        "Test Data Pool not found.");
                }

                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment);

                if (schema == null)
                {
                    return BadRequest(
                        "Test data schema not found.");
                }

                var fields = schema.Sections
                    .SelectMany(section => section.Fields)
                    .Where(field =>
                        string.Equals(
                            field.PoolCode,
                            pool.PoolCode,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (fields.Count == 0)
                {
                    return BadRequest(
                        "The selected test case does not declare this pool.");
                }

                JsonObject? document;

                try
                {
                    document =
                        JsonNode.Parse(request.DataJson) as JsonObject;
                }
                catch (JsonException)
                {
                    return BadRequest(
                        "DataJson must be a valid JSON object.");
                }

                if (document == null)
                {
                    return BadRequest(
                        "DataJson must be a JSON object.");
                }

                foreach (var field in fields)
                {
                    var fieldName =
                        field.PoolFieldName ?? field.Name;

                    if (!document.ContainsKey(fieldName))
                    {
                        return BadRequest(
                            $"Missing pool field '{fieldName}'.");
                    }
                }

                /*
                 * SQL preserves the existing RecordKey
                 * and rejects non-Available records.
                 */
                var result = await _poolRepository.UpdateRecordAsync(
                                        poolId,
                                        recordId,
                                        document.ToJsonString(),
                                        userId.Value);

                return Ok(result);
            }
            catch (TestDataValidationException ex)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to update Test Data Pool record. PoolId={PoolId}, RecordId={RecordId}",
                    poolId,
                    recordId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to update Test Data Pool record.");
            }
        }

        [HttpGet("pools/{poolId:int}/records")]
        public async Task<IActionResult> GetPoolRecords(
            [FromRoute] int poolId,
            [FromQuery] int testCaseAssignmentId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null)
        {
            if (poolId <= 0 || testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "PoolId and TestCaseAssignmentId are required.");
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            try
            {
                /*
                 * Resolve the selected test case assignment.
                 */
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                {
                    return NotFound(
                        "Test case assignment not found.");
                }

                /*
                 * Preserve assignment-based authorization.
                 */
                if (assignment.AssignedUserId != userId.Value)
                {
                    return Forbid();
                }

                /*
                 * Resolve the reflected schema.
                 */
                var schema =
                    await _service.GetSchemaAsyncV2(
                        assignment);

                if (schema == null)
                {
                    return NotFound(
                        "Test data schema not found.");
                }

                /*
                 * Resolve the pool in the assignment environment.
                 */
                var pool =
                    await _poolRepository.GetStatusAsync(
                        poolId,
                        assignment.EnvironmentId);

                if (pool == null)
                {
                    return NotFound(
                        "Test Data Pool not found.");
                }

                /*
                 * Verify that the selected test case
                 * declares this pool.
                 */
                var isDeclared = schema.Sections
                    .SelectMany(section => section.Fields)
                    .Any(field =>
                        string.Equals(
                            field.PoolCode,
                            pool.PoolCode,
                            StringComparison.OrdinalIgnoreCase));

                if (!isDeclared)
                {
                    return NotFound(
                        "The selected test case does not use this pool.");
                }

                /*
                 * Retrieve paginated records.
                 */
                var result =
                    await _poolRepository.GetRecordsPagedAsync(
                        poolId,
                        pageNumber,
                        pageSize,
                        search);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve Test Data Pool records. " +
                    "PoolId={PoolId}, AssignmentId={AssignmentId}",
                    poolId,
                    testCaseAssignmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve Test Data Pool records.");
            }
        }

        [HttpPost("pools/{poolId:int}/records/{recordId:long}/reset")]
        public async Task<IActionResult> ResetPoolRecord(
            [FromRoute] int poolId,
            [FromRoute] long recordId,
            [FromQuery] int testCaseAssignmentId)
        {
            if (poolId <= 0 ||
                recordId <= 0 ||
                testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "Valid pool, record and assignment IDs are required.");
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
                return Unauthorized();

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                    return NotFound(
                        "Test case assignment not found.");

                if (assignment.AssignedUserId != userId.Value)
                    return Forbid();

                var pool = await _poolRepository.GetStatusAsync(
                    poolId,
                    assignment.EnvironmentId);

                if (pool == null)
                    return NotFound(
                        "Test Data Pool not found.");

                var schema =
                    await _service.GetSchemaAsyncV2(assignment);

                if (schema == null ||
                    !schema.Sections
                        .SelectMany(s => s.Fields)
                        .Any(f => string.Equals(
                            f.PoolCode,
                            pool.PoolCode,
                            StringComparison.OrdinalIgnoreCase)))
                {
                    return BadRequest(
                        "The selected test case does not declare this pool.");
                }

                var result = await _poolRepository.ResetStatusAsync(
                    poolId,
                    recordId,
                    userId.Value);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to reset pool record. PoolId={PoolId}, RecordId={RecordId}",
                    poolId,
                    recordId);

                return StatusCode(500,
                    "Failed to reset Test Data Pool record.");
            }
        }

        [HttpPost("pools/{poolId:int}/reset-all")]
        public async Task<IActionResult> ResetAllPoolRecords(
            [FromRoute] int poolId,
            [FromQuery] int testCaseAssignmentId)
        {
            if (poolId <= 0 || testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "Valid pool and assignment IDs are required.");
            }

            var userId = this.GetAuditUserId();

            if (userId == null)
                return Unauthorized();

            try
            {
                var assignment =
                    await _repository.ResolveAssignmentAsyncV2(
                        testCaseAssignmentId);

                if (assignment == null)
                    return NotFound(
                        "Test case assignment not found.");

                if (assignment.AssignedUserId != userId.Value)
                    return Forbid();

                var pool = await _poolRepository.GetStatusAsync(
                    poolId,
                    assignment.EnvironmentId);

                if (pool == null)
                    return NotFound(
                        "Test Data Pool not found.");

                var schema =
                    await _service.GetSchemaAsyncV2(assignment);

                if (schema == null ||
                    !schema.Sections
                        .SelectMany(s => s.Fields)
                        .Any(f => string.Equals(
                            f.PoolCode,
                            pool.PoolCode,
                            StringComparison.OrdinalIgnoreCase)))
                {
                    return BadRequest(
                        "The selected test case does not declare this pool.");
                }

                var result = await _poolRepository.ResetStatusAsync(
                    poolId,
                    null,
                    userId.Value);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to reset all pool records. PoolId={PoolId}",
                    poolId);

                return StatusCode(500,
                    "Failed to reset Test Data Pool records.");
            }
        }

    }
}