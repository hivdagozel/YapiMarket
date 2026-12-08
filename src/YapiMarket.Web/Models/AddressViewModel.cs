using System.ComponentModel.DataAnnotations;
using YapiMarket.Application.Addresses;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace YapiMarket.Web.Models;

public sealed class AddressViewModel
{
    [Required(ErrorMessage = "Adres başlığı gereklidir.")]
    [StringLength(50, ErrorMessage = "Başlık en fazla 50 karakter olabilir.")]
    [Display(Name = "Adres başlığı")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Alıcı adı soyadı gereklidir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Alıcı adı soyadı 2–100 karakter olmalıdır.")]
    [Display(Name = "Alıcı adı soyadı")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası gereklidir.")]
    [RegularExpression(@"^0[0-9]{10}$", ErrorMessage = "Telefonu başında 0 ile, boşluksuz 11 rakam olarak yazın.")]
    [Display(Name = "Telefon numarası")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "İl gereklidir.")]
    [StringLength(60, ErrorMessage = "İl en fazla 60 karakter olabilir.")]
    [Display(Name = "İl")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "İlçe gereklidir.")]
    [StringLength(60, ErrorMessage = "İlçe en fazla 60 karakter olabilir.")]
    [Display(Name = "İlçe")]
    public string District { get; set; } = string.Empty;

    [Required(ErrorMessage = "Posta kodu gereklidir.")]
    [RegularExpression(@"^[0-9]{5}$", ErrorMessage = "Posta kodu 5 rakam olmalıdır.")]
    [Display(Name = "Posta kodu")]
    public string PostalCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açık adres gereklidir.")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Açık adres 10–500 karakter olmalıdır.")]
    [Display(Name = "Açık adres")]
    public string AddressLine { get; set; } = string.Empty;

    [BindNever, ValidateNever]
    public IReadOnlyList<string> Provinces { get; set; } = [];
    [BindNever, ValidateNever]
    public IReadOnlyList<string> Districts { get; set; } = [];

    public AddressInput ToInput() => new(Title, RecipientName, PhoneNumber, City, District, PostalCode, AddressLine);
}
