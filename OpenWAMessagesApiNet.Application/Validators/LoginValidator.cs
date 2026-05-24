using FluentValidation;
using OpenWAMessagesApiNet.Application.DTOs.Auth;

namespace OpenWAMessagesApiNet.Application.Validators;

public class LoginValidator : AbstractValidator<LoginDto>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Password)
            .NotEmpty();
    }
}
