using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.BLL.DTOs;

namespace Web.ViewModel.Instructor;

public sealed class EarningsViewModel
{
    public InstructorEarningsDto Earnings { get; set; } = null!;
    public IReadOnlyList<PayoutRequestDto> Requests { get; set; } = Array.Empty<PayoutRequestDto>();
    public PayoutRequestFormViewModel Request { get; set; } = new();
    public IReadOnlyList<SelectListItem> PayoutMethods { get; set; } = Array.Empty<SelectListItem>();
}

public sealed class PayoutRequestFormViewModel
{
    [Range(typeof(decimal), "0.01", "99999999")]
    public decimal Amount { get; set; }

    [Required]
    public string PayoutMethod { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string AccountDetails { get; set; } = string.Empty;
}
