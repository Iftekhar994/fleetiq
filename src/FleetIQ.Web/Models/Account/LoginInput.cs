using System.ComponentModel.DataAnnotations;

namespace FleetIQ.Web.Models.Account;

public sealed class LoginInput
{
    [Required, EmailAddress, StringLength(256)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = "";

    [Required, StringLength(1024), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [StringLength(2048)]
    public string? ReturnUrl { get; set; }
}
