using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

public static class XmlUtils
{
    public static string SerializeToXml<T>(T obj, XmlSerializerNamespaces? ns = null)
    {
        var serializer = new XmlSerializer(typeof(T));

        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), // no BOM
            Indent = true,
            OmitXmlDeclaration = true // <-- critical to prevent SQL’s “unable to switch the encoding”
        };

        using var sw = new StringWriterWithEncoding(Encoding.UTF8);
        using (var xw = XmlWriter.Create(sw, settings))
        {
            if (ns != null) serializer.Serialize(xw, obj, ns);
            else serializer.Serialize(xw, obj);
        }

        return sw.ToString();
    }

    private sealed class StringWriterWithEncoding : StringWriter
    {
        private readonly Encoding _enc;
        public StringWriterWithEncoding(Encoding enc) => _enc = enc;
        public override Encoding Encoding => _enc;
    }
}