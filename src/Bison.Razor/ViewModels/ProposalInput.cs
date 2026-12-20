namespace Bison.Razor.ViewModels;

using System.ComponentModel.DataAnnotations;

public class ProposalInput
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Enter a valid taxon id.")]
    public int? TaxonId { get; set; }

    [Required(ErrorMessage = "Please enter a message.")]
    public string Content { get; set; } = "";
}