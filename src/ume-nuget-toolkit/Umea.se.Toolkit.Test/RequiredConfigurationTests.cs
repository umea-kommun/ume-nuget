using Microsoft.Extensions.Configuration;
using Shouldly;
using Umea.se.Toolkit.Configuration;
using Umea.se.Toolkit.Configuration.Exceptions;
using Umea.se.Toolkit.Test.Infrastructure;

namespace Umea.se.Toolkit.Test;

public sealed class RequiredConfigurationTests
{
    private const string ValidAuthentication = """
        { "Authentication": { "TokenServiceUrl": "https://auth.umea.se", "Audience": "internal:app", "PollSeconds": 30, "GroupGuids": { "Admin": "guid" } } }
        """;

    [Fact]
    public void GetValue_AllRequiredValuesConfigured_ReturnsBoundObject()
    {
        AuthenticationSettings authentication = Config(ValidAuthentication).Get<AuthenticationSettings>("Authentication");

        authentication.TokenServiceUrl.ShouldBe("https://auth.umea.se");
        authentication.PollSeconds.ShouldBe(30);
        authentication.GroupGuids.Admin.ShouldBe("guid");
    }

    [Fact]
    public void GetValue_MissingRequiredString_ThrowsNotFoundWithFullKey()
    {
        RequiredConfig config = Config("""{ "Authentication": { "TokenServiceUrl": "https://auth.umea.se", "PollSeconds": 30, "GroupGuids": { "Admin": "guid" } } }""");

        Should.Throw<ConfigurationNotFoundException>(() => config.Get<AuthenticationSettings>("Authentication"))
            .Message.ShouldBe("Configuration [Authentication:Audience] was not found");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetValue_EmptyRequiredString_ThrowsEmpty(string audience)
    {
        RequiredConfig config = Build(Builder(ValidAuthentication).WithConfiguration("Authentication:Audience", audience));

        Should.Throw<ConfigurationEmptyException>(() => config.Get<AuthenticationSettings>("Authentication"))
            .Message.ShouldBe("Configuration [Authentication:Audience] must not be empty");
    }

    [Fact]
    public void GetValue_EmptyRequiredStringInNestedObject_ThrowsWithNestedKey()
    {
        RequiredConfig config = Build(Builder(ValidAuthentication).WithConfiguration("Authentication:GroupGuids:Admin", ""));

        Should.Throw<ConfigurationEmptyException>(() => config.Get<AuthenticationSettings>("Authentication"))
            .Message.ShouldBe("Configuration [Authentication:GroupGuids:Admin] must not be empty");
    }

    [Fact]
    public void GetValue_MissingRequiredNestedObject_ThrowsNotFound()
    {
        RequiredConfig config = Config("""{ "Authentication": { "TokenServiceUrl": "https://auth.umea.se", "Audience": "internal:app", "PollSeconds": 30 } }""");

        Should.Throw<ConfigurationNotFoundException>(() => config.Get<AuthenticationSettings>("Authentication"))
            .Message.ShouldBe("Configuration [Authentication:GroupGuids] was not found");
    }

    [Fact]
    public void GetValue_MissingRequiredValueType_ThrowsNotFoundInsteadOfDefaultingToZero()
    {
        RequiredConfig config = Config("""{ "Authentication": { "TokenServiceUrl": "https://auth.umea.se", "Audience": "internal:app", "GroupGuids": { "Admin": "guid" } } }""");

        Should.Throw<ConfigurationNotFoundException>(() => config.Get<AuthenticationSettings>("Authentication"))
            .Message.ShouldBe("Configuration [Authentication:PollSeconds] was not found");
    }

    [Fact]
    public void GetValue_EmptyRequiredStringInOptionalNestedObject_Throws()
    {
        RequiredConfig config = Config("""{ "Service": { "Retry": { "Policy": "" } } }""");

        Should.Throw<ConfigurationEmptyException>(() => config.Get<ServiceSettings>("Service"))
            .Message.ShouldBe("Configuration [Service:Retry:Policy] must not be empty");
    }

    [Fact]
    public void GetValue_NullableRequiredAndOptionalMembers_MayBeMissingOrEmpty()
    {
        ServiceSettings service = Config("""{ "Service": { "Description": "" } }""").Get<ServiceSettings>("Service");

        service.Description.ShouldBe("");
        service.Note.ShouldBeNull();
        service.Retry.ShouldBeNull();
    }

    [Fact]
    public void GetValue_MissingRequiredStringWithInitializer_ThrowsNotFoundInsteadOfUsingInitializer()
    {
        RequiredConfig config = Config("""{ "Defaulted": { "Other": "value" } }""");

        Should.Throw<ConfigurationNotFoundException>(() => config.Get<DefaultedSettings>("Defaulted"))
            .Message.ShouldBe("Configuration [Defaulted:Secret] was not found");
    }

    [Fact]
    public void GetValue_RequiredArrayConfiguredEmpty_IsAccepted()
    {
        OriginsSettings origins = Config("""{ "Origins": { "Allowed": [] } }""").Get<OriginsSettings>("Origins");

        origins.Allowed.ShouldBeEmpty();
    }

    [Fact]
    public void GetValue_RenamedKey_ThrowsWithConfigurationKeyName()
    {
        RequiredConfig config = Config("""{ "Renamed": { "Other": "value" } }""");

        Should.Throw<ConfigurationNotFoundException>(() => config.Get<RenamedSettings>("Renamed"))
            .Message.ShouldBe("Configuration [Renamed:service-url] was not found");
    }

    [Fact]
    public void GetArray_EmptyRequiredStringInElement_ThrowsWithIndexedKey()
    {
        RequiredConfig config = Config("""{ "Services": [ { "Retry": { "Policy": "linear" } }, { "Retry": { "Policy": "" } } ] }""");

        Should.Throw<ConfigurationEmptyException>(() => config.GetAll<ServiceEntry>("Services"))
            .Message.ShouldBe("Configuration [Services:1:Retry:Policy] must not be empty");
    }

    [Fact]
    public void TryGetValue_MissingSection_ReturnsNull()
    {
        Config(ValidAuthentication).TryGet<ServiceSettings>("Service").ShouldBeNull();
    }

    [Fact]
    public void TryGetValue_SectionMissingRequiredValue_Throws()
    {
        RequiredConfig config = Config("""{ "Service": { "Retry": { "Other": "value" } } }""");

        Should.Throw<ConfigurationNotFoundException>(() => config.TryGet<ServiceSettings>("Service"));
    }

    [Fact]
    public void GetRequiredValue_ConfiguredValue_ReturnsIt()
    {
        Config("""{ "ConnectionStrings": { "Db": "Server=x" } }""").GetRequired("ConnectionStrings:Db").ShouldBe("Server=x");
    }

    [Fact]
    public void GetRequiredValue_MissingValue_ThrowsNotFound()
    {
        Should.Throw<ConfigurationNotFoundException>(() => Config("{}").GetRequired("ConnectionStrings:Db"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetRequiredValue_EmptyValue_ThrowsEmpty(string value)
    {
        RequiredConfig config = Build(TestApplicationConfigBuilder.CreateBuilder().WithConfiguration("ConnectionStrings:Db", value));

        Should.Throw<ConfigurationEmptyException>(() => config.GetRequired("ConnectionStrings:Db"))
            .Message.ShouldBe("Configuration [ConnectionStrings:Db] must not be empty");
    }

    private static ConfigurationBuilder Builder(string json)
    {
        return TestApplicationConfigBuilder.CreateBuilder().WithJson(json);
    }

    private static RequiredConfig Config(string json)
    {
        return Build(Builder(json));
    }

    private static RequiredConfig Build(ConfigurationBuilder builder)
    {
        return new RequiredConfig(builder.Build());
    }

    public sealed class AuthenticationSettings
    {
        public required string TokenServiceUrl { get; init; }
        public required string Audience { get; init; }
        public required int PollSeconds { get; init; }
        public required GroupGuidsSettings GroupGuids { get; init; }
    }

    public sealed class GroupGuidsSettings
    {
        public required string Admin { get; init; }
    }

    public sealed class ServiceSettings
    {
        public required string? Note { get; init; }
        public string Description { get; init; } = "default";
        public RetrySettings? Retry { get; init; }
    }

    public sealed class ServiceEntry
    {
        public RetrySettings? Retry { get; init; }
    }

    public sealed class RetrySettings
    {
        public required string Policy { get; init; }
    }

    public sealed class DefaultedSettings
    {
        public required string Secret { get; init; } = "fallback";
    }

    public sealed class OriginsSettings
    {
        public required string[] Allowed { get; init; }
    }

    public sealed class RenamedSettings
    {
        [ConfigurationKeyName("service-url")]
        public required string ServiceUrl { get; init; }
    }

    private sealed class RequiredConfig(IConfiguration configuration) : ApplicationConfigBase(configuration)
    {
        public override bool IsEnvironmentSafe => true;

        public T Get<T>(string key) where T : class => GetValue<T>(key);

        public T? TryGet<T>(string key) where T : class => TryGetValue<T>(key);

        public T[] GetAll<T>(string key) where T : class, new() => GetArray<T>(key);

        public string GetRequired(string key) => GetRequiredValue(key);
    }
}

