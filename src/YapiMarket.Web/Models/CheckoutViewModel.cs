using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using YapiMarket.Application.Addresses;
using YapiMarket.Application.Cart;

namespace YapiMarket.Web.Models;

public class CheckoutViewModel
{
    public Guid RequestId { get; set; } = Guid.NewGuid();
    [Range(1, int.MaxValue, ErrorMessage = "Bir teslimat adresi seçin.")]
    public int AddressId { get; set; }
    [StringLength(30)] public string? CouponCode { get; set; }
    [BindNever, ValidateNever] public CartSnapshot Cart { get; set; } = new([]);
    [BindNever, ValidateNever] public IReadOnlyList<AddressDetails> Addresses { get; set; } = [];
}
