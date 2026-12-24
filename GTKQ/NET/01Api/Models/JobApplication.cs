
using System.ComponentModel.DataAnnotations;

public class JobApplication
{
    public int Id { get; set; }

    public int UserId { get; set; }

    [Required, StringLength(100)]
    public string Company { get; set; } = "";

    [Required, StringLength(100)]
    public string Role { get; set; } = "";

    public DateTime AppliedOn { get; set; }
}