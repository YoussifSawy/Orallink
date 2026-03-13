

public class StudentFileDto
{
    public long FileId { get; set; }
    public string PatientName { get; set; }
    //public DateTime CreationDate { get; set; }
    public string? SubmittedDate { get; set; }    // add this

    public string CreationDate { get; set; }   // 👈 نخليه string عشان نتحكم في الفورمات
    //public DateOnly CreationDate { get; set; }
    //public bool Graded { get; set; }
    public bool Graded { get; set; }           // 👈 Boolean

    //public string? Grade { get; internal set; }
    public double? Grade { get; set; }   // 👈 نخليها string زي DoctorGrade

}