using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using AutomationAPI.Repositories.TestRunner;
using Microsoft.Data.SqlClient;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AutomationAPI.Repositories
{
    public class TestDataValidationException : Exception
    {
        public TestDataValidationException(string message) : base(message) { }
    }

    public class TestDataConflictException : Exception
    {
        public TestDataConflictException(string message) : base(message) { }
    }

    public class TestDataJsonValidationException : Exception
    {
        public List<string> Errors { get; }

        public TestDataJsonValidationException(List<string> errors)
            : base($"The JSON doesn't match the test data model ({errors.Count} problem{(errors.Count == 1 ? "" : "s")}).")
        {
            Errors = errors;
        }
    }

    public class TestDataService
    {
        private readonly ITestDataRepository _repository;
        private readonly ITestSuitesRepository _testSuites;
        private readonly IReleaseRepository _releases;

        private readonly ITestDataPoolRepository _poolRepository;

        public TestDataService(
            ITestDataRepository repository,
            ITestSuitesRepository testSuites,
            IReleaseRepository releases,
            ITestDataPoolRepository poolRepository)
        {
            _repository = repository;
            _testSuites = testSuites;
            _releases = releases;
            _poolRepository = poolRepository;
        }


        public async Task<List<TestDataTestCaseV2>> GetMyTestCasesAsyncV2(
            Guid userId,
            int environmentId)
        {
            var testCases =
                (await _repository.GetMyTestCasesAsyncV2(
                    userId,
                    environmentId))
                .ToList();

            return testCases;
        }


        public async Task<List<TestDataTestCase>> GetMyTestCasesAsync(Guid userId, int environmentId)
        {
            var testCases = (await _repository.GetMyTestCasesAsync(userId, environmentId)).ToList();

            foreach (var group in testCases.Where(t => t.ReleaseId.HasValue).GroupBy(t => t.ReleaseId!.Value))
            {
                var folder = (await _releases.GetByIdAsync(group.Key))?.ReleaseFolderPath;
                if (string.IsNullOrWhiteSpace(folder)) continue;

                var libraries = await _testSuites.GetLibrariesAsync(folder);
                foreach (var testCase in group)
                {
                    var flow = FindTestDataFlow(libraries, testCase.LibraryName, testCase.ClassName, testCase.MethodName);
                    testCase.FlowName = string.IsNullOrEmpty(flow) ? null : TestDataSchemaReader.FlowNameOf(flow);
                }
            }

            return testCases;
        }

        private static LibraryMethodInfo? FindModelMethodV2(
            IEnumerable<LibraryInfo> libraries,
            string entryMethod)
        {
            return libraries
                .SelectMany(l => l.Classes)
                .SelectMany(c => c.Methods)
                .FirstOrDefault(m =>
                    m.MethodName.Equals(
                        entryMethod,
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    !string.IsNullOrEmpty(m.TestDataFlow));
        }


        public async Task<TestDataFlowSchema?> GetSchemaAsyncV2(
            TestDataAssignmentV2 assignment)
        {
            if (string.IsNullOrWhiteSpace(assignment.ActiveLocationPath))
            {
                throw new TestDataValidationException(
                    "The test suite does not have an active location configured.");
            }

            var libraries = await _testSuites.GetLibrariesAsync(
                assignment.ActiveLocationPath);

            var method = FindModelMethodV2(
                libraries,
                assignment.EntryMethod);

            if (method == null)
            {
                return null;
            }

            var schema = TestDataSchemaReader.Read(
                assignment.ActiveLocationPath,
                method.TestDataFlow);

            var (notes, noteWarnings) =
                ParseNotes(
                    schema,
                    method.TestDataNotes);

            var synced =
                (await _repository.UpsertModelSectionsAsync(
                    schema.FlowName,
                    schema.Sections.Select(s => s.SectionName)))
                .Where(s =>
                    s.SectionId.HasValue &&
                    s.SectionName != null)
                .ToDictionary(
                    s => s.SectionName!,
                    s => s.SectionId!.Value,
                    StringComparer.Ordinal);

            return new TestDataFlowSchema
            {
                FlowName = schema.FlowName,
                ModelType = schema.ModelType,
                Warnings = schema.Warnings
                    .Concat(noteWarnings)
                    .ToList(),

                Notes = notes,

                Sections = schema.Sections
                    .Select(s => new TestDataSectionSchema
                    {
                        SectionId = synced.TryGetValue(
                            s.SectionName,
                            out var id)
                                ? id
                                : 0,

                        SectionName = s.SectionName,
                        IsList = s.IsList,
                        Fields = s.Fields,
                        DefaultRows = s.DefaultRows
                    })
                    .ToList()
            };
        }

        public async Task<TestDataFlowSchema?> GetSchemaAsync(TestDataAssignment assignment)
        {
            if (string.IsNullOrWhiteSpace(assignment.ReleaseFolderPath))
                throw new TestDataValidationException("The test case's release has no folder configured.");

            var libraries = await _testSuites.GetLibrariesAsync(assignment.ReleaseFolderPath);
            var method = FindModelMethod(libraries, assignment.LibraryName, assignment.ClassName, assignment.MethodName);
            if (method == null)
                return null;

            var schema = TestDataSchemaReader.Read(assignment.ReleaseFolderPath, method.TestDataFlow);
            var (notes, noteWarnings) = ParseNotes(schema, method.TestDataNotes);

            var synced = (await _repository.UpsertModelSectionsAsync(schema.FlowName, schema.Sections.Select(s => s.SectionName)))
                .Where(s => s.SectionId.HasValue && s.SectionName != null)
                .ToDictionary(s => s.SectionName!, s => s.SectionId!.Value, StringComparer.Ordinal);

            return new TestDataFlowSchema
            {
                FlowName = schema.FlowName,
                ModelType = schema.ModelType,
                Warnings = schema.Warnings.Concat(noteWarnings).ToList(),
                Notes = notes,
                Sections = schema.Sections.Select(s => new TestDataSectionSchema
                {
                    SectionId = synced.TryGetValue(s.SectionName, out var id) ? id : 0,
                    SectionName = s.SectionName,
                    IsList = s.IsList,
                    Fields = s.Fields,
                    DefaultRows = s.DefaultRows
                }).ToList()
            };
        }

        public async Task<TestDataDocumentView> GetDataAsync(string libraryName, string className, string methodName,
            TestDataFlowSchema schema, Guid userId, int environmentId)
        {
            var record = await _repository.GetDocumentAsync(libraryName, className, methodName, userId, environmentId);
            var view = new TestDataDocumentView { Version = record?.Version, ModifiedOn = record?.ModifiedOn };
            if (record == null || record.FlowName != schema.FlowName)
                return view;

            var document = ParseDocument(record.DataJson);
            foreach (var section in schema.Sections)
            {
                var rows = ReadSection(schema, section, document);
                if (rows != null)
                    view.Sections.Add(new TestDataSectionRows { SectionId = section.SectionId, SectionName = section.SectionName, Rows = rows });
            }
            return view;
        }

        public async Task<(
    TestDataSaveResult Result,
    List<string> CopiedSections
)> CopyAllFromEnvironmentAsyncV2(
    TestDataAssignmentV2 assignment,
    TestDataFlowSchema schema,
    int sourceEnvironmentId,
    int targetEnvironmentId,
    Guid userId,
    long? expectedVersion)
        {
            if (sourceEnvironmentId <= 0)
            {
                throw new TestDataValidationException(
                    "Source environment is required."
                );
            }

            if (sourceEnvironmentId == targetEnvironmentId)
            {
                throw new TestDataValidationException(
                    "Choose a different environment to copy from."
                );
            }

            var source =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    sourceEnvironmentId
                );

            if (source == null ||
                string.IsNullOrWhiteSpace(source.DataJson))
            {
                throw new TestDataValidationException(
                    "There is no saved test data to copy from that environment."
                );
            }

            var target =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    targetEnvironmentId
                );

            if (target?.Version != expectedVersion)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            var sourceDocument =
                ParseDocument(source.DataJson);

            var copy = new JsonObject();

            var copiedSections =
                new List<string>();

            foreach (var section in schema.Sections)
            {
                /*
                 * Root-section fields live directly
                 * on the JSON document.
                 */
                if (IsRootSection(schema, section))
                {
                    var copiedAnyField = false;

                    foreach (var field in section.Fields)
                    {
                        if (!sourceDocument.TryGetPropertyValue(
                            field.Name,
                            out var value))
                        {
                            continue;
                        }

                        copy[field.Name] =
                            value?.DeepClone();

                        copiedAnyField = true;
                    }

                    if (copiedAnyField)
                    {
                        copiedSections.Add(
                            section.SectionName
                        );
                    }

                    continue;
                }

                /*
                 * Normal object/list sections are stored
                 * under their section name.
                 */
                if (!sourceDocument.TryGetPropertyValue(
                    section.SectionName,
                    out var sectionValue))
                {
                    continue;
                }

                copy[section.SectionName] =
                    sectionValue?.DeepClone();

                copiedSections.Add(
                    section.SectionName
                );
            }

            if (copiedSections.Count == 0)
            {
                throw new TestDataValidationException(
                    "There is no saved test data to copy from that environment."
                );
            }

            var result =
                await _repository.SaveDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    targetEnvironmentId,
                    copy.ToJsonString(),
                    target?.Version
                );

            if (result.IsConflict)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            return (
                result,
                copiedSections
            );
        }

        public async Task<(
    TestDataSaveResult Result,
    List<string> CopiedSections
)> CopyAllFromTestCaseAsyncV2(
    TestDataAssignmentV2 targetAssignment,
    TestDataFlowSchema targetSchema,
    int sourceTestCaseId,
    int sourceReleaseId,
    int environmentId,
    Guid userId,
    long? expectedVersion)
        {
            if (sourceTestCaseId <= 0)
            {
                throw new TestDataValidationException(
                    "Source test case is required."
                );
            }

            if (sourceReleaseId <= 0)
            {
                throw new TestDataValidationException(
                    "Source release is required."
                );
            }

            /*
             * Load the source test case's saved JSON.
             *
             * Same:
             *   User
             *   Environment
             *
             * Different:
             *   TestCaseId
             *   potentially ReleaseId
             */
            var source =
                await _repository.GetDocumentAsyncV2(
                    sourceTestCaseId,
                    sourceReleaseId,
                    userId,
                    environmentId
                );

            if (source == null ||
                string.IsNullOrWhiteSpace(source.DataJson))
            {
                throw new TestDataValidationException(
                    "There is no saved test data to copy from that test case."
                );
            }

            /*
             * Load the current target document.
             */
            var target =
                await _repository.GetDocumentAsyncV2(
                    targetAssignment.TestCaseId,
                    targetAssignment.ReleaseId,
                    userId,
                    environmentId
                );

            /*
             * Optimistic concurrency check.
             */
            if (target?.Version != expectedVersion)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            var sourceDocument =
                ParseDocument(source.DataJson);

            var copy =
                new JsonObject();

            var copiedSections =
                new List<string>();

            /*
             * Important:
             *
             * We only copy fields/sections that exist
             * in the TARGET test case's reflected model.
             *
             * That prevents old or unrelated source JSON
             * from being blindly copied into the target.
             */
            foreach (var section in targetSchema.Sections)
            {
                if (IsRootSection(
                    targetSchema,
                    section))
                {
                    var copiedAnyField = false;

                    foreach (var field in section.Fields)
                    {
                        if (!sourceDocument
                            .TryGetPropertyValue(
                                field.Name,
                                out var value))
                        {
                            continue;
                        }

                        copy[field.Name] =
                            value?.DeepClone();

                        copiedAnyField = true;
                    }

                    if (copiedAnyField)
                    {
                        copiedSections.Add(
                            section.SectionName
                        );
                    }

                    continue;
                }

                if (!sourceDocument
                    .TryGetPropertyValue(
                        section.SectionName,
                        out var sectionValue))
                {
                    continue;
                }

                copy[section.SectionName] =
                    sectionValue?.DeepClone();

                copiedSections.Add(
                    section.SectionName
                );
            }

            if (copiedSections.Count == 0)
            {
                throw new TestDataValidationException(
                    "The selected test case has no compatible saved test data to copy."
                );
            }

            /*
             * Save into the CURRENT/TARGET test case.
             */
            var result =
                await _repository.SaveDocumentAsyncV2(
                    targetAssignment.TestCaseId,
                    targetAssignment.ReleaseId,
                    userId,
                    environmentId,
                    copy.ToJsonString(),
                    target?.Version
                );

            if (result.IsConflict)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            return (
                result,
                copiedSections
            );
        }

        public async Task<TestDataDocumentView> GetDataFromTestCaseAsyncV2(
            int sourceTestCaseId,
            int sourceReleaseId,
            TestDataFlowSchema targetSchema,
            Guid userId,
            int environmentId)
        {
            var record =
                await _repository.GetDocumentAsyncV2(
                    sourceTestCaseId,
                    sourceReleaseId,
                    userId,
                    environmentId
                );

            var view = new TestDataDocumentView
            {
                Version = null,
                ModifiedOn = record?.ModifiedOn
            };

            if (record == null ||
                string.IsNullOrWhiteSpace(record.DataJson))
            {
                return view;
            }

            var document =
                ParseDocument(record.DataJson);

            /*
             * IMPORTANT:
             *
             * We intentionally use the TARGET schema here.
             *
             * That means only sections that are understood by
             * the currently selected test case are returned.
             */
            foreach (var section in targetSchema.Sections)
            {
                var rows =
                    ReadSection(
                        targetSchema,
                        section,
                        document
                    );

                if (rows == null)
                {
                    continue;
                }

                view.Sections.Add(
                    new TestDataSectionRows
                    {
                        SectionId =
                            section.SectionId,

                        SectionName =
                            section.SectionName,

                        Rows =
                            rows
                    }
                );
            }

            return view;
        }

        public async Task<string> GetRuntimeDocumentAsync(TestDataAssignment assignment, string flowName)
        {
            var record = await _repository.GetDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName,
                assignment.AssignedUser, assignment.EnvironmentId!.Value);
            return record != null && record.FlowName == flowName ? record.DataJson : "{}";
        }

        public async Task<string> GetRuntimeDocumentAsyncV2(
    TestDataAssignmentV2 assignment,
    TestDataFlowSchema schema,
    int executionId,
    string scenarioPath)
        {
            if (executionId <= 0)
            {
                throw new TestDataValidationException(
                    "ExecutionId is required for pool resolution.");
            }

            if (string.IsNullOrWhiteSpace(scenarioPath))
            {
                throw new TestDataValidationException(
                    "ScenarioPath is required for pool resolution.");
            }

            scenarioPath = scenarioPath.Trim();

            /*
             * 1. Retrieve existing runtime JSON.
             *
             * This preserves the current test data document.
             */
            var existingJson =
                await GetRuntimeDocumentAsyncV2(assignment);

            /*
             * 2. Identify the selected scenario.
             */
            var section = schema.Sections.FirstOrDefault(
                s => string.Equals(
                    s.SectionName,
                    scenarioPath,
                    StringComparison.OrdinalIgnoreCase));

            if (section == null)
            {
                throw new TestDataValidationException(
                    $"Scenario '{scenarioPath}' was not found " +
                    $"in the '{schema.FlowName}' model.");
            }

            /*
             * 3. Discover pools declared by the scenario.
             */
            var poolGroups = section.Fields
                .Where(f => !string.IsNullOrWhiteSpace(f.PoolCode))
                .GroupBy(
                    f => f.PoolCode!,
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

            /*
             * No pool attributes:
             * Return existing JSON unchanged.
             */
            if (poolGroups.Count == 0)
            {
                return existingJson;
            }

            /*
             * 4. Retrieve saved checkbox configurations.
             */
            if (!assignment.AssignedUserId.HasValue)
            {
                throw new TestDataValidationException(
                    "The test case assignment has no assigned user.");
            }

            var configurations =
                await _poolRepository.GetConfigurationsAsync(
                    assignment.TestCaseAssignmentId,
                    assignment.EnvironmentId,
                    assignment.AssignedUserId.Value);

            /*
             * 5. Work with a temporary JSON document.
             *
             * We never save these resolved values
             * into aut.TestCaseData.
             */
            var document = ParseDocument(existingJson);

            foreach (var poolGroup in poolGroups)
            {
                var poolCode = poolGroup.Key;

                /*
                 * Missing configuration means unchecked.
                 */
                var enabled = configurations.Any(
                    c =>
                        c.UseDataPool &&
                        string.Equals(
                            c.PoolCode,
                            poolCode,
                            StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(
                            c.ScenarioPath,
                            scenarioPath,
                            StringComparison.OrdinalIgnoreCase));

                if (!enabled)
                {
                    continue;
                }

                /*
                 * 6. Reserve one complete pool record.
                 *
                 * Execution validation must already
                 * have succeeded in the controller.
                 */
                var reservation =
                    await _poolRepository.ReserveAsync(
                        executionId,
                        assignment.TestCaseAssignmentId,
                        assignment.EnvironmentId,
                        poolCode,
                        scenarioPath);

                /*
                 * 7. Parse the selected pool record.
                 */
                var poolData =
                    ParseDocument(reservation.DataJson);

                /*
                 * 8. Locate the target JSON section.
                 */
                JsonObject target;

                if (IsRootSection(schema, section))
                {
                    target = document;
                }
                else
                {
                    if (document[section.SectionName] is JsonObject existingSection)
                    {
                        target = existingSection;
                    }
                    else if (!document.ContainsKey(section.SectionName))
                    {
                        target = new JsonObject();

                        document[section.SectionName] = target;
                    }
                    else
                    {
                        throw new TestDataValidationException(
                            $"Scenario '{scenarioPath}' must be a JSON object.");
                    }
                }

                /*
                 * 9. Replace only annotated fields.
                 */
                foreach (var field in poolGroup)
                {
                    var poolFieldName =
                        field.PoolFieldName ?? field.Name;

                    if (!poolData.TryGetPropertyValue(
                        poolFieldName,
                        out var value))
                    {
                        throw new TestDataValidationException(
                            $"Pool '{poolCode}' does not contain " +
                            $"required field '{poolFieldName}'.");
                    }

                    target[field.Name] =
                        value?.DeepClone();
                }
            }

            /*
             * 10. Return effective runtime JSON.
             *
             * The original database document
             * remains unchanged.
             */
            return document.ToJsonString();
        }

        public async Task<string> GetRuntimeDocumentAsyncV2(
            TestDataAssignmentV2 assignment)
        {
            if (assignment.AssignedUserId == null)
            {
                throw new TestDataValidationException(
                    "The test case assignment does not have an assigned user."
                );
            }

            if (assignment.EnvironmentId <= 0)
            {
                throw new TestDataValidationException(
                    "The test case assignment does not have an environment."
                );
            }

            var record =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    assignment.AssignedUserId.Value,
                    assignment.EnvironmentId
                );

            if (record == null ||
                string.IsNullOrWhiteSpace(record.DataJson))
            {
                return "{}";
            }

            return record.DataJson;
        }

        public async Task<(TestDataSaveResult Result, List<Dictionary<string, string?>> SavedRows)> SaveSectionAsync(
            TestDataAssignment assignment, TestDataFlowSchema schema, TestDataSectionSchema section,
            List<Dictionary<string, string?>> rows, Guid userId, int environmentId, long? expectedVersion)
        {
            var record = await _repository.GetDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName, userId, environmentId);
            if (record?.Version != expectedVersion)
                throw new TestDataConflictException(ConflictMessage);

            var document = record == null || record.FlowName != schema.FlowName ? new JsonObject() : ParseDocument(record.DataJson);
            var cleanRows = ValidateRows(section, rows);

            if (IsRootSection(schema, section))
            {
                var values = cleanRows.FirstOrDefault() ?? new Dictionary<string, JsonNode?>();
                foreach (var field in section.Fields)
                    document[field.Name] = values.TryGetValue(field.Name, out var v) ? v : null;
            }
            else if (section.IsList)
            {
                var array = new JsonArray();
                foreach (var row in cleanRows)
                    array.Add(ToObject(row));
                document[section.SectionName] = array;
            }
            else
            {
                document[section.SectionName] = ToObject(cleanRows.FirstOrDefault() ?? new Dictionary<string, JsonNode?>());
            }

            var result = await _repository.SaveDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName,
                userId, environmentId, schema.FlowName, document.ToJsonString(), record?.Version);
            if (result.IsConflict)
                throw new TestDataConflictException(ConflictMessage);

            var savedRows = cleanRows
                .Select(r => r.ToDictionary(kv => kv.Key, kv => ToText(kv.Value), StringComparer.Ordinal))
                .ToList();
            return (result, savedRows);
        }

        public async Task<(TestDataSaveResult Result, List<string> CopiedSections)> CopyAllAsync(
            TestDataAssignment target, TestDataFlowSchema schema,
            string sourceLibrary, string sourceClass, string sourceMethod, int sourceEnvironmentId,
            int targetEnvironmentId, Guid userId, long? expectedVersion)
        {
            var source = await _repository.GetDocumentAsync(sourceLibrary, sourceClass, sourceMethod, userId, sourceEnvironmentId);
            if (source == null || source.FlowName != schema.FlowName)
                throw new TestDataValidationException("There's no saved test data to copy from there.");

            var targetRecord = await _repository.GetDocumentAsync(target.LibraryName, target.ClassName, target.MethodName, userId, targetEnvironmentId);
            if (targetRecord?.Version != expectedVersion)
                throw new TestDataConflictException(ConflictMessage);

            var sourceDocument = ParseDocument(source.DataJson);
            var copy = new JsonObject();
            var copied = new List<string>();
            foreach (var section in schema.Sections)
            {
                var keys = IsRootSection(schema, section)
                    ? section.Fields.Select(f => f.Name)
                    : new[] { section.SectionName };
                var any = false;
                foreach (var key in keys)
                {
                    if (!sourceDocument.TryGetPropertyValue(key, out var node)) continue;
                    copy[key] = node?.DeepClone();
                    any = true;
                }
                if (any) copied.Add(section.SectionName);
            }

            if (copied.Count == 0)
                throw new TestDataValidationException("There's no saved test data to copy from there.");

            var result = await _repository.SaveDocumentAsync(target.LibraryName, target.ClassName, target.MethodName,
                userId, targetEnvironmentId, schema.FlowName, copy.ToJsonString(), targetRecord?.Version);
            if (result.IsConflict)
                throw new TestDataConflictException(ConflictMessage);

            return (result, copied);
        }

        public async Task<TestDataEffectiveDocument> GetEffectiveDocumentAsync(TestDataAssignment assignment, TestDataFlowSchema schema,
            Guid userId, int environmentId)
        {
            var record = await _repository.GetDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName, userId, environmentId);
            var saved = record == null || record.FlowName != schema.FlowName ? new JsonObject() : ParseDocument(record.DataJson);

            var document = new JsonObject();
            var savedSections = new List<string>();
            foreach (var section in schema.Sections)
            {
                var isSaved = ReadSection(schema, section, saved) != null;
                if (isSaved) savedSections.Add(section.SectionName);

                if (IsRootSection(schema, section))
                {
                    var defaults = section.DefaultRows.FirstOrDefault();
                    foreach (var field in section.Fields)
                    {
                        document[field.Name] = isSaved
                            ? (saved.TryGetPropertyValue(field.Name, out var v) && v != null ? v.DeepClone() : Placeholder(field))
                            : DefaultValue(field, defaults);
                    }
                }
                else if (section.IsList)
                {
                    var array = new JsonArray();
                    if (isSaved)
                        foreach (var row in saved[section.SectionName]!.AsArray().OfType<JsonObject>())
                            array.Add(FullRow(section, row));
                    else
                        foreach (var row in section.DefaultRows)
                            array.Add(DefaultRow(section, row));
                    document[section.SectionName] = array;
                }
                else
                {
                    document[section.SectionName] = isSaved
                        ? FullRow(section, saved[section.SectionName]!.AsObject())
                        : DefaultRow(section, section.DefaultRows.FirstOrDefault());
                }
            }

            return new TestDataEffectiveDocument { Version = record?.Version, Document = document, SavedSections = savedSections };
        }

        public async Task<(TestDataSaveResult Result, List<string> Conversions, List<string> Sections)> SaveJsonAsync(
            TestDataAssignment assignment, TestDataFlowSchema schema, string json, string? sectionName,
            Guid userId, int environmentId, long? expectedVersion)
        {
            TestDataSectionSchema? section = null;
            if (!string.IsNullOrEmpty(sectionName))
            {
                section = schema.Sections.FirstOrDefault(s => s.SectionName == sectionName)
                    ?? throw new TestDataValidationException($"\"{sectionName}\" isn't a section of the {schema.FlowName} model.");
            }

            var validation = section == null
                ? TestDataJsonValidator.ValidateDocument(schema, json)
                : TestDataJsonValidator.ValidateSection(schema, section, json);
            if (!validation.IsValid)
                throw new TestDataJsonValidationException(validation.Errors);

            var record = await _repository.GetDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName, userId, environmentId);
            if (record?.Version != expectedVersion)
                throw new TestDataConflictException(ConflictMessage);

            var document = record == null || record.FlowName != schema.FlowName ? new JsonObject() : ParseDocument(record.DataJson);
            var sections = new List<string>();

            if (section == null)
            {
                foreach (var (key, value) in validation.Document!)
                    document[key] = value?.DeepClone();
                sections = schema.Sections
                    .Where(s => IsRootSection(schema, s) ? s.Fields.Any(f => validation.Document!.ContainsKey(f.Name)) : validation.Document!.ContainsKey(s.SectionName))
                    .Select(s => s.SectionName).ToList();
            }
            else if (IsRootSection(schema, section))
            {
                var values = validation.Section!.AsObject();
                foreach (var field in section.Fields)
                {
                    if (values.TryGetPropertyValue(field.Name, out var v)) document[field.Name] = v?.DeepClone();
                    else document.Remove(field.Name);
                }
                sections.Add(section.SectionName);
            }
            else
            {
                document[section.SectionName] = validation.Section!.DeepClone();
                sections.Add(section.SectionName);
            }

            var result = await _repository.SaveDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName,
                userId, environmentId, schema.FlowName, document.ToJsonString(), record?.Version);
            if (result.IsConflict)
                throw new TestDataConflictException(ConflictMessage);

            return (result, validation.Conversions, sections);
        }



        public async Task<(TestDataSaveResult Result,List<string> Conversions,List<string> Sections)> SaveJsonAsyncV2(
            TestDataAssignmentV2 assignment,
            TestDataFlowSchema schema,
            string json,
            string? sectionName,
            Guid userId,
            int environmentId,
            long? expectedVersion)
        {
            TestDataSectionSchema? section = null;

            if (!string.IsNullOrEmpty(sectionName))
            {
                section = schema.Sections.FirstOrDefault(
                    s => s.SectionName == sectionName
                )
                ?? throw new TestDataValidationException(
                    $"\"{sectionName}\" isn't a section of the {schema.FlowName} model."
                );
            }

            var validation =
                section == null
                    ? TestDataJsonValidator.ValidateDocument(
                        schema,
                        json
                    )
                    : TestDataJsonValidator.ValidateSection(
                        schema,
                        section,
                        json
                    );

            if (!validation.IsValid)
            {
                throw new TestDataJsonValidationException(
                    validation.Errors
                );
            }

            var record =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId
                );

            if (record?.Version != expectedVersion)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            var document =
                record == null
                    ? new JsonObject()
                    : ParseDocument(record.DataJson);

            var sections = new List<string>();

            // Whole request JSON
            if (section == null)
            {
                foreach (var item in validation.Document!)
                {
                    document[item.Key] =
                        item.Value?.DeepClone();
                }

                sections = schema.Sections
                    .Where(s =>
                        IsRootSection(schema, s)
                            ? s.Fields.Any(
                                f =>
                                    validation.Document!
                                        .ContainsKey(f.Name)
                            )
                            : validation.Document!
                                .ContainsKey(s.SectionName)
                    )
                    .Select(s => s.SectionName)
                    .ToList();
            }

            // Root section JSON
            else if (IsRootSection(schema, section))
            {
                var values =
                    validation.Section!.AsObject();

                foreach (var field in section.Fields)
                {
                    if (values.TryGetPropertyValue(
                        field.Name,
                        out var value))
                    {
                        document[field.Name] =
                            value?.DeepClone();
                    }
                    else
                    {
                        document.Remove(field.Name);
                    }
                }

                sections.Add(
                    section.SectionName
                );
            }

            // Normal/list section JSON
            else
            {
                document[section.SectionName] =
                    validation.Section!.DeepClone();

                sections.Add(
                    section.SectionName
                );
            }

            var result =
                await _repository.SaveDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId,
                    document.ToJsonString(),
                    record?.Version
                );

            if (result.IsConflict)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            return (
                result,
                validation.Conversions,
                sections
            );
        }

        public async Task<(TestDataSaveResult? Result, List<string> Sections)> ResetAsync(
            TestDataAssignment assignment, TestDataFlowSchema schema, string? sectionName,
            Guid userId, int environmentId, long? expectedVersion)
        {
            var record = await _repository.GetDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName, userId, environmentId);
            if (record?.Version != expectedVersion)
                throw new TestDataConflictException(ConflictMessage);
            if (record == null || record.FlowName != schema.FlowName)
                return (null, new List<string>());

            var document = ParseDocument(record.DataJson);
            var targets = string.IsNullOrEmpty(sectionName)
                ? schema.Sections
                : schema.Sections.Where(s => s.SectionName == sectionName).ToList();
            if (targets.Count == 0)
                throw new TestDataValidationException($"\"{sectionName}\" isn't a section of the {schema.FlowName} model.");

            var reset = new List<string>();
            foreach (var section in targets)
            {
                if (ReadSection(schema, section, document) == null) continue;
                if (IsRootSection(schema, section))
                    foreach (var field in section.Fields) document.Remove(field.Name);
                else
                    document.Remove(section.SectionName);
                reset.Add(section.SectionName);
            }

            var result = await _repository.SaveDocumentAsync(assignment.LibraryName, assignment.ClassName, assignment.MethodName,
                userId, environmentId, schema.FlowName, document.ToJsonString(), record.Version);
            if (result.IsConflict)
                throw new TestDataConflictException(ConflictMessage);

            return (result, reset);
        }

        public async Task<(TestDataSaveResult? Result, List<string> Sections)> ResetAsyncV2(
            TestDataAssignmentV2 assignment,
            TestDataFlowSchema schema,
            string? sectionName,
            Guid userId,
            int environmentId,
            long? expectedVersion)
        {
            var record =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId
                );

            if (record?.Version != expectedVersion)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            // Nothing has ever been saved for this test case.
            if (record == null)
            {
                return (
                    null,
                    new List<string>()
                );
            }

            var document =
                ParseDocument(record.DataJson);

            var targets =
                string.IsNullOrEmpty(sectionName)
                    ? schema.Sections
                    : schema.Sections
                        .Where(
                            section =>
                                section.SectionName ==
                                sectionName
                        )
                        .ToList();

            if (targets.Count == 0)
            {
                throw new TestDataValidationException(
                    $"\"{sectionName}\" isn't a section of the {schema.FlowName} model."
                );
            }

            var resetSections =
                new List<string>();

            foreach (var section in targets)
            {
                /*
                 * If this section isn't actually saved,
                 * there is nothing to reset.
                 */
                if (ReadSection(
                        schema,
                        section,
                        document) == null)
                {
                    continue;
                }

                /*
                 * Root-model properties live directly
                 * on the JSON document.
                 */
                if (IsRootSection(schema, section))
                {
                    foreach (var field in section.Fields)
                    {
                        document.Remove(
                            field.Name
                        );
                    }
                }
                else
                {
                    /*
                     * Normal object/list sections live
                     * under their section name.
                     */
                    document.Remove(
                        section.SectionName
                    );
                }

                resetSections.Add(
                    section.SectionName
                );
            }

            /*
             * Nothing was actually saved for the requested
             * section(s), so don't touch the row/version.
             */
            if (resetSections.Count == 0)
            {
                return (
                    null,
                    resetSections
                );
            }

            var result =
                await _repository.SaveDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId,
                    document.ToJsonString(),
                    record.Version
                );

            if (result.IsConflict)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            return (
                result,
                resetSections
            );
        }

        private static JsonObject FullRow(TestDataSectionSchema section, JsonObject source)
        {
            var row = new JsonObject();
            foreach (var field in section.Fields)
                row[field.Name] = source.TryGetPropertyValue(field.Name, out var v) && v != null ? v.DeepClone() : Placeholder(field);
            return row;
        }

        private static JsonObject DefaultRow(TestDataSectionSchema section, Dictionary<string, string?>? defaults)
        {
            var row = new JsonObject();
            foreach (var field in section.Fields)
                row[field.Name] = DefaultValue(field, defaults);
            return row;
        }

        private static JsonNode? DefaultValue(TestDataFieldSchema field, Dictionary<string, string?>? defaults)
        {
            if (defaults != null && defaults.TryGetValue(field.Name, out var raw) && !string.IsNullOrEmpty(raw))
            {
                try { return ToTypedValue(field, raw, "", null); }
                catch (TestDataValidationException) { }
            }
            return Placeholder(field);
        }

        private static JsonNode? Placeholder(TestDataFieldSchema field)
        {
            if (field.Nullable) return null;
            return field.Type switch
            {
                "integer" => JsonValue.Create(0L),
                "decimal" => JsonValue.Create(0m),
                "boolean" => JsonValue.Create(false),
                "date" => JsonValue.Create("0001-01-01"),
                "enum" => field.Options?.Count > 0 ? JsonValue.Create(field.Options[0]) : null,
                _ => null
            };
        }

        private const string ConflictMessage =
            "This test case's data was changed somewhere else (another tab or user) since you opened it. Reload to get the latest, then save again.";

        private static bool IsRootSection(TestDataFlowSchema schema, TestDataSectionSchema section) =>
            !section.IsList && section.SectionName == schema.FlowName;

        private static List<Dictionary<string, string?>>? ReadSection(TestDataFlowSchema schema, TestDataSectionSchema section, JsonObject document)
        {
            if (IsRootSection(schema, section))
            {
                var present = section.Fields.Where(f => document.ContainsKey(f.Name)).ToList();
                if (present.Count == 0) return null;
                return new() { present.ToDictionary(f => f.Name, f => ToText(document[f.Name]), StringComparer.Ordinal) };
            }

            if (!document.TryGetPropertyValue(section.SectionName, out var node) || node == null)
                return null;

            if (section.IsList)
                return node is JsonArray array
                    ? array.OfType<JsonObject>().Select(ToRow).ToList()
                    : null;

            return node is JsonObject obj ? new() { ToRow(obj) } : null;
        }

        private static Dictionary<string, string?> ToRow(JsonObject obj) =>
            obj.ToDictionary(kv => kv.Key, kv => ToText(kv.Value), StringComparer.Ordinal);

        private static string? ToText(JsonNode? node)
        {
            if (node == null) return null;
            if (node is JsonValue value && value.TryGetValue<string>(out var s)) return s;
            return node.ToJsonString();
        }

        private static JsonObject ToObject(Dictionary<string, JsonNode?> row)
        {
            var obj = new JsonObject();
            foreach (var (name, value) in row)
                if (value != null) obj[name] = value;
            return obj;
        }

        private static JsonObject ParseDocument(string? json)
        {
            try
            {
                return JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json) as JsonObject ?? new JsonObject();
            }
            catch (JsonException)
            {
                return new JsonObject();
            }
        }

        private static List<Dictionary<string, JsonNode?>> ValidateRows(TestDataSectionSchema section, List<Dictionary<string, string?>> rows)
        {
            var fields = section.Fields.ToDictionary(f => f.Name, StringComparer.Ordinal);
            var cleanRows = (rows ?? new())
                .Select(r => r ?? new Dictionary<string, string?>())
                .Where(r => r.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                .ToList();

            if (!section.IsList && cleanRows.Count > 1)
                throw new TestDataValidationException($"{section.SectionName} holds a single row, but {cleanRows.Count} were sent.");

            var result = new List<Dictionary<string, JsonNode?>>();
            for (var i = 0; i < cleanRows.Count; i++)
            {
                var row = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
                foreach (var (name, raw) in cleanRows[i])
                {
                    if (!fields.TryGetValue(name, out var field))
                        throw new TestDataValidationException($"{section.SectionName} has no field named \"{name}\" in the model.");

                    var value = ToTypedValue(field, raw, section.SectionName, section.IsList ? i + 1 : null);
                    if (value != null) row[name] = value;
                }
                result.Add(row);
            }
            return result;
        }

        private static JsonNode? ToTypedValue(TestDataFieldSchema field, string? raw, string sectionName, int? row)
        {
            var value = (raw ?? "").Trim();
            if (value.Length == 0) return null;

            JsonNode Fail(string expected) => throw new TestDataValidationException(
                $"{sectionName}{(row.HasValue ? $" row {row}" : "")}.{field.Name}: \"{value}\" is not a valid {expected}.");

            switch (field.Type)
            {
                case "integer":
                    if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l)) return Fail("whole number");
                    if ((field.Min.HasValue && l < field.Min) || (field.Max.HasValue && l > field.Max))
                        return Fail($"whole number in range {field.Min}..{field.Max}");
                    return JsonValue.Create(l);
                case "decimal":
                    return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? JsonValue.Create(d) : Fail("number");
                case "date":
                    if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) return Fail("date");
                    return JsonValue.Create(dt.TimeOfDay == TimeSpan.Zero
                        ? dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                        : dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture));
                case "boolean":
                    if (value is "1" || value.Equals("yes", StringComparison.OrdinalIgnoreCase) || value.Equals("true", StringComparison.OrdinalIgnoreCase)) return JsonValue.Create(true);
                    if (value is "0" || value.Equals("no", StringComparison.OrdinalIgnoreCase) || value.Equals("false", StringComparison.OrdinalIgnoreCase)) return JsonValue.Create(false);
                    return Fail("yes/no value");
                case "enum":
                    var match = field.Options?.FirstOrDefault(o => o.Equals(value, StringComparison.OrdinalIgnoreCase));
                    return match != null ? JsonValue.Create(match) : Fail($"choice ({string.Join(", ", field.Options ?? new())})");
                default:
                    return JsonValue.Create(value);
            }
        }

        private static string? FindTestDataFlow(IEnumerable<LibraryInfo> libraries, string libraryName, string className, string methodName) =>
            FindModelMethod(libraries, libraryName, className, methodName)?.TestDataFlow;

        private static LibraryMethodInfo? FindModelMethod(IEnumerable<LibraryInfo> libraries, string libraryName, string className, string methodName)
        {
            return libraries
                .Where(l => l.LibraryName.Equals(libraryName, StringComparison.OrdinalIgnoreCase))
                .SelectMany(l => l.Classes)
                .Where(c => c.ClassName == className)
                .SelectMany(c => c.Methods)
                .FirstOrDefault(m => m.MethodName == methodName && !string.IsNullOrEmpty(m.TestDataFlow));
        }

        public static (List<TestDataNote> Notes, List<string> Warnings) ParseNotes(TestDataFlowSchema schema, IEnumerable<string>? rawNotes)
        {
            var notes = new List<TestDataNote>();
            var warnings = new List<string>();

            foreach (var raw in rawNotes ?? Enumerable.Empty<string>())
            {
                TestDataNote note;
                try
                {
                    using var json = JsonDocument.Parse(raw);
                    var root = json.RootElement;
                    note = new TestDataNote
                    {
                        Section = ReadString(root, "section"),
                        Field = ReadString(root, "field"),
                        Message = ReadString(root, "message") ?? ""
                    };
                }
                catch (JsonException)
                {
                    note = new TestDataNote { Message = raw };
                }

                if (string.IsNullOrWhiteSpace(note.Message)) continue;

                var section = note.Section == null ? null
                    : schema.Sections.FirstOrDefault(s => s.SectionName == note.Section);
                if (note.Section != null && section == null)
                {
                    warnings.Add($"TestDataNote: section \"{note.Section}\" isn't in {schema.FlowName} - shown as a general note.");
                    note.Section = null;
                    note.Field = null;
                }
                else if (note.Field != null && (section == null || section.Fields.All(f => f.Name != note.Field)))
                {
                    warnings.Add(section == null
                        ? $"TestDataNote: field \"{note.Field}\" needs a section - shown as a general note."
                        : $"TestDataNote: field \"{note.Field}\" isn't in section {section.SectionName} - shown as a section note.");
                    note.Field = null;
                }

                notes.Add(note);
            }

            return (notes, warnings);
        }

        private static string? ReadString(JsonElement root, string name) =>
            root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? (string.IsNullOrWhiteSpace(value.GetString()) ? null : value.GetString()!.Trim())
                : null;


        public async Task<TestDataDocumentView> GetDataAsyncV2(
            TestDataAssignmentV2 assignment,
            TestDataFlowSchema schema,
            Guid userId,
            int environmentId)
        {
            var record =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId
                );

            var view = new TestDataDocumentView
            {
                Version = record?.Version,
                ModifiedOn = record?.ModifiedOn
            };

            if (record == null)
            {
                return view;
            }

            var document = ParseDocument(
                record.DataJson
            );

            foreach (var section in schema.Sections)
            {
                var rows = ReadSection(
                    schema,
                    section,
                    document
                );

                if (rows != null)
                {
                    view.Sections.Add(
                        new TestDataSectionRows
                        {
                            SectionId =
                                section.SectionId,

                            SectionName =
                                section.SectionName,

                            Rows = rows
                        }
                    );
                }
            }

            return view;
        }

        public async Task<TestDataEffectiveDocument> GetEffectiveDocumentAsyncV2(
    TestDataAssignmentV2 assignment,
    TestDataFlowSchema schema,
    Guid userId,
    int environmentId)
        {
            var record =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId
                );

            var saved =
                record == null
                    ? new JsonObject()
                    : ParseDocument(record.DataJson);

            var document = new JsonObject();
            var savedSections = new List<string>();

            foreach (var section in schema.Sections)
            {
                var isSaved =
                    ReadSection(
                        schema,
                        section,
                        saved
                    ) != null;

                if (isSaved)
                {
                    savedSections.Add(
                        section.SectionName
                    );
                }

                if (IsRootSection(schema, section))
                {
                    var defaults =
                        section.DefaultRows.FirstOrDefault();

                    foreach (var field in section.Fields)
                    {
                        document[field.Name] =
                            isSaved
                                ? saved.TryGetPropertyValue(
                                    field.Name,
                                    out var value
                                ) && value != null
                                    ? value.DeepClone()
                                    : Placeholder(field)

                                : DefaultValue(
                                    field,
                                    defaults
                                );
                    }
                }
                else if (section.IsList)
                {
                    var array = new JsonArray();

                    if (isSaved)
                    {
                        foreach (
                            var row in
                            saved[section.SectionName]!
                                .AsArray()
                                .OfType<JsonObject>())
                        {
                            array.Add(
                                FullRow(
                                    section,
                                    row
                                )
                            );
                        }
                    }
                    else
                    {
                        foreach (
                            var row in
                            section.DefaultRows)
                        {
                            array.Add(
                                DefaultRow(
                                    section,
                                    row
                                )
                            );
                        }
                    }

                    document[section.SectionName] =
                        array;
                }
                else
                {
                    document[section.SectionName] =
                        isSaved
                            ? FullRow(
                                section,
                                saved[section.SectionName]!
                                    .AsObject()
                            )
                            : DefaultRow(
                                section,
                                section.DefaultRows
                                    .FirstOrDefault()
                            );
                }
            }

            return new TestDataEffectiveDocument
            {
                Version = record?.Version,
                Document = document,
                SavedSections = savedSections
            };
        }

        public async Task<(TestDataSaveResult Result,List<Dictionary<string, string?>> SavedRows)> SaveSectionAsyncV2(
            TestDataAssignmentV2 assignment,
            TestDataFlowSchema schema,
            TestDataSectionSchema section,
            List<Dictionary<string, string?>> rows,
            Guid userId,
            int environmentId,
            long? expectedVersion)
        {
            var record =
                await _repository.GetDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId
                );

            if (record?.Version != expectedVersion)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            var document =
                record == null
                    ? new JsonObject()
                    : ParseDocument(record.DataJson);

            var cleanRows = ValidateRows(
                section,
                rows
            );

            if (IsRootSection(schema, section))
            {
                var values =
                    cleanRows.FirstOrDefault()
                    ?? new Dictionary<string, JsonNode?>();

                foreach (var field in section.Fields)
                {
                    document[field.Name] =
                        values.TryGetValue(
                            field.Name,
                            out var value
                        )
                            ? value
                            : null;
                }
            }
            else if (section.IsList)
            {
                var array = new JsonArray();

                foreach (var row in cleanRows)
                {
                    array.Add(
                        ToObject(row)
                    );
                }

                document[section.SectionName] = array;
            }
            else
            {
                var row =
                    cleanRows.FirstOrDefault()
                    ?? new Dictionary<string, JsonNode?>();

                document[section.SectionName] =
                    ToObject(row);
            }

            var result =
                await _repository.SaveDocumentAsyncV2(
                    assignment.TestCaseId,
                    assignment.ReleaseId,
                    userId,
                    environmentId,
                    document.ToJsonString(),
                    record?.Version
                );

            if (result.IsConflict)
            {
                throw new TestDataConflictException(
                    ConflictMessage
                );
            }

            var savedRows = cleanRows
                .Select(row =>
                    row.ToDictionary(
                        item => item.Key,
                        item => ToText(item.Value),
                        StringComparer.Ordinal
                    )
                )
                .ToList();

            return (
                result,
                savedRows
            );
        }

    }
}
