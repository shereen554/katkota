using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public class RoleRequest
{
    [Required(ErrorMessage = "RoleNameRequired")]
    [StringLength(256, ErrorMessage = "RoleNameLength")]
    [System.ComponentModel.Description("Role name; required, maximum 256 characters. Built-in Admin and Customer roles cannot be renamed or deleted.")]
    public string Name { get; set; } = "";
}
