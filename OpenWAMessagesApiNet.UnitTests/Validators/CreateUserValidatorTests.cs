using FluentAssertions;
using OpenWAMessagesApiNet.Application.DTOs.User;
using OpenWAMessagesApiNet.Application.Validators;

namespace OpenWAMessagesApiNet.UnitTests.Validators;

public class CreateUserValidatorTests
{
    private readonly CreateUserValidator _validator = new();

    [Fact]
    public void ShouldPass_WhenAllFieldsAreValid()
    {
        var dto = new CreateUserDto
        {
            Name = "Test User",
            Email = "test@test.com",
            Password = "123456",
            Role = "Operator"
        };

        var result = _validator.Validate(dto);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void ShouldFail_WhenEmailIsInvalid()
    {
        var dto = new CreateUserDto
        {
            Name = "Test",
            Email = "invalid-email",
            Password = "123456",
            Role = "Operator"
        };

        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void ShouldFail_WhenPasswordIsTooShort()
    {
        var dto = new CreateUserDto
        {
            Name = "Test",
            Email = "test@test.com",
            Password = "123",
            Role = "Operator"
        };

        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password");
    }

    [Fact]
    public void ShouldFail_WhenRoleIsInvalid()
    {
        var dto = new CreateUserDto
        {
            Name = "Test",
            Email = "test@test.com",
            Password = "123456",
            Role = "InvalidRole"
        };

        var result = _validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Role");
    }
}
