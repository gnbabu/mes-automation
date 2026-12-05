using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{

    public sealed class OnBaseUploader : IOnBaseUploader
    {
        private readonly IOnBaseRepository _repo;
        private readonly IOnBaseClient _client;
        private readonly OnBaseOptions _options;
        private readonly ILogger<OnBaseUploader> _logger;

        public OnBaseUploader(IOnBaseRepository repo, IOnBaseClient client, IOptions<OnBaseOptions> options, ILogger<OnBaseUploader> logger)
        {
            _repo = repo;
            _client = client;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<int> GetSubmittedFileIdAsync(int docId, byte[] fileBytes, string originalFileName, CancellationToken ct)
        {
            // This mirrors OnBaseInterface.GetSubmitedFileID(docID, fileBytes, fileName) in your code. [1](https://maximus365-my.sharepoint.com/personal/rohitnagvenkar_maximus_com/Documents/Microsoft%20Copilot%20Chat%20Files/OnBaseInterface.txt)
            var xml = OnBaseXmlFactory.BuildDocumentOnlyXml(docId, fileBytes);

            var xmlFileName = $"{Path.GetFileNameWithoutExtension(originalFileName)}.xml";
            var response = await _client.UploadXmlAsync(xmlFileName, xml, ct);

            if (int.TryParse(response.OnBaseDocumentID, out var onBaseId))
            {
                // mirror your db ingestion of OnBaseDocumentID as needed
                await _repo.SetOnBaseDocumentIdAsync(docId, onBaseId, ct); // same idea exists in your legacy SubmitFile path [1](https://maximus365-my.sharepoint.com/personal/rohitnagvenkar_maximus_com/Documents/Microsoft%20Copilot%20Chat%20Files/OnBaseInterface.txt)
                return onBaseId;
            }
            return 0;
        }

        public async Task<int> GetSubmittedFileIdAsync(int regId, int docId, byte[] fileBytes, string originalFileName, CancellationToken ct)
        {
            // This mirrors the overload that builds KW list based on usp_GetOnBaseDocumentDetail. [1](https://maximus365-my.sharepoint.com/personal/rohitnagvenkar_maximus_com/Documents/Microsoft%20Copilot%20Chat%20Files/OnBaseInterface.txt)
            var ds = await _repo.GetOnBaseDocumentDetailAsync(regId, docId, ct);
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count < 1)
            {
                _logger.LogWarning("No OnBaseDocumentDetail found for RegId={RegId}, DocId={DocId}", regId, docId);
                return 0;
            }

            var xml = OnBaseXmlFactory.BuildDocumentWithKwListXml(ds.Tables[0].Rows[0], regId, fileBytes);

            var xmlFileName = $"{Path.GetFileNameWithoutExtension(originalFileName)}.xml";
            var response = await _client.UploadXmlAsync(xmlFileName, xml, ct);

            if (int.TryParse(response.OnBaseDocumentID, out var onBaseId))
            {
                await _repo.SetOnBaseDocumentIdAsync(docId, onBaseId, ct);
                return onBaseId;
            }
            return 0;
        }
    }

}
