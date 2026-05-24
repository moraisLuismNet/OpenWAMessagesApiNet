using FluentValidation;
using OpenWAMessagesApiNet.Application.DTOs.User;

namespace OpenWAMessagesApiNet.Application.Validators;

public class CreateUserValidator : AbstractValidator<CreateUserDto>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(6)
            .MaximumLength(100);

        RuleFor(x => x.Role)
            .Must(r => r is "Admin" or "Operator" or "Viewer")
            .WithMessage("Role must be Admin, Operator, or Viewer");
    }
}
