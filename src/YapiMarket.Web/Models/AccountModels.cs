using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace YapiMarket.Web.Models;

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "Ad soyad gereklidir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2–100 karakter olmalıdır.")]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta gereklidir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [StringLength(256)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre gereklidir.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Şifre 8–128 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifreyi tekrar girin.")]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre tekrar")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "E-posta gereklidir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [StringLength(256)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre gereklidir.")]
    [StringLength(128)]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Beni hatırla")]
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class ProfileViewModel
{
    [Required(ErrorMessage = "Ad soyad gereklidir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2–100 karakter olmalıdır.")]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = string.Empty;
    [BindNever, ValidateNever]
    public string Email { get; set; } = string.Empty;
    [BindNever, ValidateNever]
    public IReadOnlyList<string> Roles { get; set; } = [];
}
