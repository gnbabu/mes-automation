using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Linq;

namespace Shared.Extensions
{
    public static class XmlExtensions
    {
        public static string ToXml(this SubmitOnBaseDocumentOnly request)
        {
            var xDoc = new XDocument(new XDeclaration("1.0", "utf-8", null));
            var docs = new XElement("Documents", new XAttribute("Count", "1"));
            var doc = new XElement("Document",
                new XElement("RequestID", request.RequestID),
                new XElement("FileTypeID", request.FileTypeID),
                new XElement("Image_Blob", Convert.ToBase64String(request.Image_Blob))
            );
            docs.Add(doc);
            xDoc.Add(docs);
            return xDoc.Declaration + xDoc.ToString(SaveOptions.DisableFormatting);
        }

        public static string ToXml(this SubmitOnBaseDocument request)
        {
            var xDoc = new XDocument(new XDeclaration("1.0", "utf-8", null));
            var docs = new XElement("Documents", new XAttribute("Count", "1"));
            var kwList = new XElement("KWList",
                new XElement("keyword", request.Tax_ID, new XAttribute("ID", "Tax_ID-NP")),
                new XElement("keyword", request.Request_Type, new XAttribute("ID", "Request_Type-NP")),
                new XElement("keyword", request.Provider_ID, new XAttribute("ID", "Provider_ID-NP")),
                new XElement("keyword", request.NPI, new XAttribute("ID", "NPI-NP")),
                new XElement("keyword", request.Taxonomy, new XAttribute("ID", "Taxonomy-NP")),
                new XElement("keyword", request.Zip5, new XAttribute("ID", "Zip5-NP")),
                new XElement("keyword", request.Extended_Zip, new XAttribute("ID", "Extended_Zip-NP")),
                new XElement("keyword", request.PDMS_Reg_ID, new XAttribute("ID", "PDMS_Reg_ID-NP")),
                new XElement("keyword", request.Document_Type, new XAttribute("ID", "Document_Type-NP")),
                new XElement("keyword", request.Application_Type, new XAttribute("ID", "Application_Type-NP"))
            );

            var doc = new XElement("Document",
                new XElement("RequestID", request.RequestID),
                new XElement("FileTypeID", request.FileTypeID),
                kwList,
                new XElement("Image_Blob", Convert.ToBase64String(request.Image_Blob))
            );

            docs.Add(doc);
            xDoc.Add(docs);
            return xDoc.Declaration + xDoc.ToString(SaveOptions.DisableFormatting);
        }
    }

}
