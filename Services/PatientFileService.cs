using Dapper;
using Microsoft.Data.SqlClient;
using Oralink.Models;

namespace Oralink.Services
{
    public class PatientFileService : IPatientFileService
    {
        private readonly string _connectionString;

        public PatientFileService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<long> Create(int studentId, PatientFiles patientFile)
        {
            using var connection = new SqlConnection(_connectionString);

            patientFile.StudentId = studentId;
            patientFile.CreationDate = DateTime.UtcNow;
            patientFile.IsSubmitted = false;

            // 🔒 تجاهل أي قيمة قادمة من الطالب
            patientFile.AiGrade = null;
            patientFile.DoctorGrade = null;
            patientFile.FeedBack = null;

            var sql = @"
        INSERT INTO PatientFiles
        (
            StudentId, PatientName, Gender, MaritalStatus, BirthDate,
            Occupation, Address, Phone, Department,
            PhysicianName, PhysicianPhone, LastVisit,
            ReasonForVisit, ChiefComplaint,
            Onset, Course, Severity, Distribution,
            PrecipitatingFactors, RelievingFactors,
            LocationAndRadiation, AssociatedSymptoms, PreviousTreatment,
            prePatientImage, PostPatientImage, XRay,
            DepartmentData, MedicalHistory, DentalHistory,
            CreationDate, IsSubmitted
        )
        VALUES
        (
            @StudentId, @PatientName, @Gender, @MaritalStatus, @BirthDate,
            @Occupation, @Address, @Phone, @Department,
            @PhysicianName, @PhysicianPhone, @LastVisit,
            @ReasonForVisit, @ChiefComplaint,
            @Onset, @Course, @Severity, @Distribution,
            @PrecipitatingFactors, @RelievingFactors,
            @LocationAndRadiation, @AssociatedSymptoms, @PreviousTreatment,
            @prePatientImage, @PostPatientImage, @XRay,
            @DepartmentData, @MedicalHistory, @DentalHistory,
            @CreationDate, @IsSubmitted
        );

        SELECT CAST(SCOPE_IDENTITY() as bigint);
    ";

            return await connection.ExecuteScalarAsync<long>(sql, patientFile);
        }


        public async Task<bool> Update(long fileId, int studentId, PatientFiles patientFile)
        {
            using var connection = new SqlConnection(_connectionString);

            var sql = @"
    UPDATE PatientFiles
    SET
        PatientName = @PatientName,
        Gender = @Gender,
        MaritalStatus = @MaritalStatus,
        BirthDate = @BirthDate,
        Occupation = @Occupation,
        Address = @Address,
        Phone = @Phone,
        Department = @Department,
        PhysicianName = @PhysicianName,
        PhysicianPhone = @PhysicianPhone,
        LastVisit = @LastVisit,
        ReasonForVisit = @ReasonForVisit,
        ChiefComplaint = @ChiefComplaint,
        Onset = @Onset,
        Course = @Course,
        Severity = @Severity,
        Distribution = @Distribution,
        PrecipitatingFactors = @PrecipitatingFactors,
        RelievingFactors = @RelievingFactors,
        LocationAndRadiation = @LocationAndRadiation,
        AssociatedSymptoms = @AssociatedSymptoms,
        PreviousTreatment = @PreviousTreatment,
        prePatientImage = @prePatientImage,
        PostPatientImage = @PostPatientImage,
        XRay = @XRay,
        DepartmentData = @DepartmentData,
        MedicalHistory = @MedicalHistory,
        DentalHistory = @DentalHistory
    WHERE FileId = @FileId AND StudentId = @StudentId AND IsSubmitted = 0
";


            patientFile.FileId = fileId;
            patientFile.StudentId = studentId;

            var affectedRows = await connection.ExecuteAsync(sql, patientFile);
            return affectedRows > 0;
        }

        public async Task<PatientFiles?> GetByStudentAndPatientName(int studentId, string patientName)
        {
            using var connection = new SqlConnection(_connectionString);

            var sql = @"
                SELECT *
                FROM PatientFiles
                WHERE StudentId = @StudentId
                AND PatientName = @PatientName
                AND IsSubmitted = 0
            ";

            return await connection.QueryFirstOrDefaultAsync<PatientFiles>(
                sql,
                new { StudentId = studentId, PatientName = patientName }
            );
        }

        public async Task<IEnumerable<PatientFiles>> GetByStudentId(int studentId)
        {
            using var connection = new SqlConnection(_connectionString);

            var sql = "SELECT * FROM PatientFiles WHERE StudentId = @StudentId";

            return await connection.QueryAsync<PatientFiles>(
                sql,
                new { StudentId = studentId }
            );
        }

        public async Task<PatientFiles?> GetById(long fileId, int studentId)
        {
            using var connection = new SqlConnection(_connectionString);

            var sql = @"
                SELECT *
                FROM PatientFiles
                WHERE FileId = @FileId AND StudentId = @StudentId
            ";

            return await connection.QueryFirstOrDefaultAsync<PatientFiles>(
                sql,
                new { FileId = fileId, StudentId = studentId }
            );
        }

        public async Task<bool> Submit(long fileId, int studentId)
        {
            using var connection = new SqlConnection(_connectionString);

            var sql = @"
                UPDATE PatientFiles
                SET IsSubmitted = 1
                WHERE FileId = @FileId AND StudentId = @StudentId AND IsSubmitted = 0
            ";

            var affectedRows = await connection.ExecuteAsync(
                sql,
                new { FileId = fileId, StudentId = studentId }
            );

            return affectedRows > 0;
        }
    }
}
