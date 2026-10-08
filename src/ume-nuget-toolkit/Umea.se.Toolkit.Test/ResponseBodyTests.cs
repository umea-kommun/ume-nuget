using System.Xml.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Shouldly;
using Umea.se.Toolkit.Filters;

namespace Umea.se.Toolkit.Test;

public class ResponseBodyTests
{
    [Fact]
    public void Can_Be_Serialized_And_Deserialized_As_Xml()
    {
        ResponseBody responseBody = HttpResponseFactoryBase.BadRequest("Invalid input").ResponseBody;
        XmlSerializer serializer = new(typeof(ResponseBody));

        using StringWriter writer = new();
        serializer.Serialize(writer, responseBody);
        using StringReader reader = new(writer.ToString());
        ResponseBody? deserialized = (ResponseBody?)serializer.Deserialize(reader);

        deserialized.ShouldNotBeNull();
        deserialized.StatusCode.ShouldBe("BadRequest");
        deserialized.Message.ShouldBe("Invalid input");
    }

    [Fact]
    public void Xml_Output_Formatter_Can_Write_It()
    {
        XmlSerializerOutputFormatter formatter = new();
        OutputFormatterWriteContext context = new(
            new DefaultHttpContext(),
            (stream, encoding) => new StreamWriter(stream, encoding),
            typeof(ResponseBody),
            HttpResponseFactoryBase.Forbidden_ApiKeyInvalid().ResponseBody)
        {
            ContentType = "application/xml",
        };

        formatter.CanWriteResult(context).ShouldBeTrue();
    }
}
