using Oralink.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

public class User
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; }
    public string Role { get; set; }
    public string Email { get; set; }
    public string HashPassword { get; set; }
    public string Department { get; set; }
    public DateTime CreatedAt { get; set; }

    [JsonIgnore]  // ← this hides the property from API

    public ICollection<PatientFiles> PatientFiles { get; set; } = new List<PatientFiles>();


    // ICollection<PatientFiles> PatientFiles { get; set; }
    // public object Files { get; internal set;

}

