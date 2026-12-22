using System.ComponentModel.DataAnnotations;
using ChatServer.Infrastructure.Settings;
using FluentAssertions;

namespace ChatServer.Test.Integration.SettingsTest;

public class ValkeySettingsTest
{
    [Fact]
    public void Validation_Should_Pass_With_All_Settings()
    {
        Validate(new ValkeySettings { Host = "valkey", Port = 6379, User = "relay", Password = "secret" }).Should().BeEmpty();
    }

    [Theory]
    [InlineData("", 6379, "relay", "secret", nameof(ValkeySettings.Host))]
    [InlineData("valkey", 0, "relay", "secret", nameof(ValkeySettings.Port))]
    [InlineData("valkey", 6379, "", "secret", nameof(ValkeySettings.User))]
    [InlineData("valkey", 6379, "relay", "", nameof(ValkeySettings.Password))]
    public void Validation_Should_Fail_When_A_Setting_Is_Missing(string host, int port, string user, string password, string member)
    {
        var errors = Validate(new ValkeySettings { Host = host, Port = port, User = user, Password = password });

        errors.Should().ContainSingle().Which.MemberNames.Should().Contain(member);
    }

    private static List<ValidationResult> Validate(ValkeySettings settings)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(settings, new ValidationContext(settings), results, validateAllProperties: true);
        return results;
    }
}
