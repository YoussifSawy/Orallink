using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oralink.Services;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Linq;
using System.Collections.Generic;
using System;

namespace Oralink.Controllers
{
    // ==========================================
    // 1. Models & DTOs
    // ==========================================
    public class ToothData
    {
        public int ProbingDepth { get; set; }
        public int Recession { get; set; }
        public bool BleedingOnProbing { get; set; }
        public int Mobility { get; set; }

        // بيانات كايرو (Cairo)
        public int ToothNumber { get; set; }
        public int BuccalProbingDepth { get; set; }
        public int BuccalRecession { get; set; }
        public int MaxInterproximalCAL { get; set; }
        public int BuccalCAL => BuccalProbingDepth + BuccalRecession;
    }

    public class DepartmentDataDto
    {
        public int Age { get; set; }
        public int CigarettesPerDay { get; set; }
        public double HbA1c { get; set; }
        public string DiabetesStatus { get; set; } = "None";
        public bool HorizontalBoneLoss { get; set; }
        public bool VerticalBoneLoss { get; set; }
        public double RadiographicBoneLossPercent { get; set; }
        public int TeethLostDueToPerio { get; set; }
        public List<ToothData> Chart { get; set; } = new();
    }

    public class EngineResult
    {
        public string PrimaryDiagnosis { get; set; }
        public List<string> Reasons { get; set; } = new();
        public string TreatmentPlan { get; set; }
    }

    public class DssPatientDto { public string Name { get; set; } }
    public class DssDiagnosisDto { public string Title { get; set; } public string Explanation { get; set; } }

    public class DssFinalResponse
    {
        public DssPatientDto Patient { get; set; }
        public DssDiagnosisDto Diagnosis { get; set; }
        public string Justification { get; set; }
        public List<string> RecommendedTreatment { get; set; }
    }

    // ==========================================
    // 2. The Core Engine (تم إرجاع النصوص الأصلية)
    // ==========================================
    public class ExpertSystemEngine
    {
        public EngineResult AnalyzeCase(DepartmentDataDto input)
        {
            var result = new EngineResult();

            bool hasBoneLoss = input.HorizontalBoneLoss || input.VerticalBoneLoss || input.RadiographicBoneLossPercent > 0;
            int maxPD = input.Chart.Any() ? input.Chart.Max(t => t.ProbingDepth) : 0;
            int maxRecession = input.Chart.Any() ? input.Chart.Max(t => t.Recession) : 0;
            int maxCAL = maxPD + maxRecession;

            double totalSites = input.Chart.Count;
            double bleedingSites = input.Chart.Count(t => t.BleedingOnProbing);
            double bopPercentage = totalSites > 0 ? (bleedingSites / totalSites) * 100 : 0;

            bool hasMobility2Or3 = input.Chart.Any(t => t.Mobility >= 2);
            double rblAgeRatio = input.Age > 0 ? input.RadiographicBoneLossPercent / input.Age : 0;

            bool hasBuccalRecession = input.Chart.Any(t => t.BuccalRecession > 0);
            bool hasInterproximalAttachmentLoss = input.Chart.Any(t => t.MaxInterproximalCAL > 0);

            if (hasBoneLoss || (hasInterproximalAttachmentLoss && maxPD > 4))
            {
                return DiagnosePeriodontitis(result, maxCAL, maxPD, hasMobility2Or3, rblAgeRatio, input);
            }
            else if (hasBuccalRecession)
            {
                return DiagnoseRecession(result, input);
            }
            else
            {
                return DiagnoseGingivitis(result, maxPD, bopPercentage);
            }
        }

        private EngineResult DiagnosePeriodontitis(EngineResult result, int maxCAL, int maxPD, bool hasMobility2Or3, double rblAgeRatio, DepartmentDataDto input)
        {
            string stage = "Stage I"; string grade = "Grade B";
            double rbl = input.RadiographicBoneLossPercent;

            // النصوص نفس اللي في كودك القديم بالحرف
            if (maxCAL >= 5 || rbl > 33 || maxPD >= 6 || input.VerticalBoneLoss) { stage = "Stage III"; result.Reasons.Add($"Stage III: CAL ≥ 5mm ({maxCAL}mm), RBL > 33% ({rbl}%), or PD ≥ 6mm ({maxPD}mm)."); }
            else if (maxCAL >= 3 || rbl >= 15) { stage = "Stage II"; result.Reasons.Add($"Stage II: CAL 3–4mm ({maxCAL}mm) or RBL 15–33% ({rbl}%)."); }
            else { result.Reasons.Add($"Stage I: Initial CAL (1–2mm) and RBL < 15% ({rbl}%)."); }

            if (stage == "Stage III" && (input.TeethLostDueToPerio >= 5 || hasMobility2Or3)) { stage = "Stage IV"; result.Reasons.Add("Elevated to Stage IV: mobility grade ≥ 2 or complex tooth loss."); }

            if (rblAgeRatio > 1.0 || input.CigarettesPerDay >= 10 || input.HbA1c >= 7.0 || input.DiabetesStatus == "Uncontrolled") { grade = "Grade C"; result.Reasons.Add($"Grade C (high risk): RBL/age ratio {rblAgeRatio:F2}."); }
            else if (rblAgeRatio < 0.25 && input.CigarettesPerDay == 0 && (input.DiabetesStatus == "None" || string.IsNullOrEmpty(input.DiabetesStatus))) { grade = "Grade A"; result.Reasons.Add("Grade A: slow progression, no risk factors."); }
            else { result.Reasons.Add($"Grade B: moderate progression. RBL/age ratio {rblAgeRatio:F2}."); }

            result.PrimaryDiagnosis = $"Periodontitis ({stage}, {grade})";
            result.TreatmentPlan = "Supragingival scaling (Full arch)|Subgingival scaling (Full arch)|Polishing|Follow up|Consider Phase II Surgery if deep pockets persist";
            return result;
        }

        private EngineResult DiagnoseRecession(EngineResult result, DepartmentDataDto input)
        {
            var worstTooth = input.Chart.Where(t => t.BuccalRecession > 0).OrderByDescending(t => t.BuccalRecession).First();
            string rtClass = "RT1";

            if (worstTooth.MaxInterproximalCAL == 0) rtClass = "RT1";
            else if (worstTooth.MaxInterproximalCAL <= worstTooth.BuccalCAL) rtClass = "RT2";
            else rtClass = "RT3";

            result.PrimaryDiagnosis = $"Mucogingival Deformity - Gingival Recession ({rtClass})";
            result.Reasons.Add($"Detected gingival recession of {worstTooth.BuccalRecession}mm at tooth #{worstTooth.ToothNumber}.");
            result.TreatmentPlan = "Modify brushing technique|Polishing|Follow up|Consider Mucogingival Surgery";
            return result;
        }

        private EngineResult DiagnoseGingivitis(EngineResult result, int maxPD, double bopPercentage)
        {
            // النصوص نفس اللي في كودك القديم بالحرف
            if (maxPD > 4) { result.PrimaryDiagnosis = "Gingival Enlargement / Pseudo-pockets"; result.Reasons.Add($"Probing depth {maxPD}mm with no radiographic bone loss."); result.TreatmentPlan = "Evaluate systemic causes of enlargement|Supragingival scaling|Polishing|Follow up"; return result; }

            if (bopPercentage < 10) { result.PrimaryDiagnosis = "Clinical Periodontal Health"; result.Reasons.Add($"BOP {bopPercentage:F1}% (< 10%) — within healthy threshold."); result.TreatmentPlan = "Maintain routine oral hygiene|Follow up"; }
            else if (bopPercentage <= 30) { result.PrimaryDiagnosis = "Localized Plaque-Induced Gingivitis"; result.Reasons.Add($"BOP {bopPercentage:F1}% (10–30%) — localized inflammation."); result.TreatmentPlan = "Supragingival scaling (Full arch)|Polishing|Follow up"; }
            else { result.PrimaryDiagnosis = "Generalized Plaque-Induced Gingivitis"; result.Reasons.Add($"BOP {bopPercentage:F1}% (> 30%) — generalized inflammation."); result.TreatmentPlan = "Supragingival scaling (Full arch)|Polishing|Follow up"; }

            return result;
        }
    }

    // ==========================================
    // 3. Controller 
    // ==========================================
    [ApiController]
    [Route("api/dss-reports")]
    [Authorize(Roles = "Student")]
    public class DssIntegrationController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ExpertSystemEngine _engine;

        public DssIntegrationController(AppDbContext db)
        {
            _db = db;
            _engine = new ExpertSystemEngine();
        }

        [HttpGet("${fileId:long}")]
        public async Task<IActionResult> AnalyzePatient(long fileId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var file = await _db.PatientFiles.Include(f => f.Student)
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId);

            if (file == null) return NotFound(new { Message = "File not found." });
            if (string.IsNullOrWhiteSpace(file.DepartmentData)) return BadRequest(new { Message = "No department data found." });

            JsonNode? root;
            try { root = JsonNode.Parse(file.DepartmentData); }
            catch (JsonException) { return BadRequest(new { Message = "Invalid department data format." }); }

            var generalInfoNode = root?["generalInfo"] ?? root?["GeneralInfo"];
            int patientAge = ParseInt(generalInfoNode?["age"]?.ToString());

            var generalHealthNode = root?["generalHealth"] ?? root?["GeneralHealth"];
            int cigarettes = ParseInt(generalHealthNode?["cigarettesPerDay"]?.ToString());

            var radioNode = root?["radiographicInterpretation"] ?? root?["RadiographicInterpretation"];
            bool horizontalBoneLoss = ParseBoolSafe(radioNode?["horizontalBoneLoss"] ?? radioNode?["HorizontalBoneLoss"]);
            bool verticalBoneLoss = ParseBoolSafe(radioNode?["verticalBoneLoss"] ?? radioNode?["VerticalBoneLoss"]);
            double rblPercent = ParseDouble(radioNode?["radiographicBoneLossPercent"]?.ToString() ?? radioNode?["rblPercent"]?.ToString());

            int teethLost = ParseInt(root?["teeth"]?["Missed/Extracted"]?.ToString());

            var chartArray = (root?["periodontalChart"] ?? root?["PeriodontalChart"])?.AsArray();
            if (chartArray == null) return BadRequest(new { Message = "Periodontal chart is empty." });

            var chart = new List<ToothData>();
            foreach (var toothNode in chartArray)
            {
                var pdNode = toothNode?["probing"] ?? toothNode?["Probing"];
                var recNode = toothNode?["recession"] ?? toothNode?["Recession"];

                int maxProbing = GetMaxValueFromSurfaces(pdNode);
                int maxRecession = GetMaxValueFromSurfaces(recNode);
                int mobility = ParseInt((toothNode?["mobility"] ?? toothNode?["Mobility"])?.ToString());

                var bopNode = toothNode?["bop"] ?? toothNode?["BOP"] ?? toothNode?["BleedingOnProbing"] ?? toothNode?["pbi"];
                bool hasBop = CheckBopInSurfaces(bopNode);

                if (maxProbing == 0 && maxRecession == 0 && !hasBop && mobility == 0) continue;

                int buccalPD = ParseInt(pdNode?["b"]?.ToString());
                int buccalRec = ParseInt(recNode?["b"]?.ToString());

                int mbCal = ParseInt(pdNode?["mb"]?.ToString()) + ParseInt(recNode?["mb"]?.ToString());
                int dbCal = ParseInt(pdNode?["db"]?.ToString()) + ParseInt(recNode?["db"]?.ToString());
                int mlCal = ParseInt(pdNode?["ml"]?.ToString()) + ParseInt(recNode?["ml"]?.ToString());
                int dlCal = ParseInt(pdNode?["dl"]?.ToString()) + ParseInt(recNode?["dl"]?.ToString());
                int maxInterproximalCal = Math.Max(Math.Max(mbCal, dbCal), Math.Max(mlCal, dlCal));

                chart.Add(new ToothData
                {
                    ToothNumber = ParseInt(toothNode?["toothNumber"]?.ToString()),
                    ProbingDepth = maxProbing,
                    Recession = maxRecession,
                    BleedingOnProbing = hasBop,
                    Mobility = mobility,
                    BuccalProbingDepth = buccalPD,
                    BuccalRecession = buccalRec,
                    MaxInterproximalCAL = maxInterproximalCal
                });
            }

            if (!chart.Any()) return BadRequest(new { Message = "No valid teeth data found." });

            var rawResult = _engine.AnalyzeCase(new DepartmentDataDto
            {
                Age = patientAge,
                CigarettesPerDay = cigarettes,
                HorizontalBoneLoss = horizontalBoneLoss,
                VerticalBoneLoss = verticalBoneLoss,
                RadiographicBoneLossPercent = rblPercent,
                TeethLostDueToPerio = teethLost,
                Chart = chart
            });

            return Ok(new DssFinalResponse
            {
                Patient = new DssPatientDto { Name = file.PatientName ?? "Unknown" },
                Diagnosis = new DssDiagnosisDto { Title = rawResult.PrimaryDiagnosis, Explanation = BuildExplanation(rawResult.PrimaryDiagnosis, chart, horizontalBoneLoss) },
                Justification = string.Join(" ", rawResult.Reasons),
                RecommendedTreatment = rawResult.TreatmentPlan.Split('|').Select(s => s.Trim()).ToList()
            });
        }

        // ==========================================
        // Helpers
        // ==========================================
        private static bool CheckBopInSurfaces(JsonNode? node)
        {
            if (node == null) return false;

            if (node is JsonValue)
            {
                string val = node.ToString().Trim().ToLower();
                return val == "yes" || val == "true" || val == "1" || val == "y" || val == "t" || val == "ye" || (int.TryParse(val, out int b) && b > 0);
            }

            foreach (var surface in new[] { "mb", "b", "db", "ml", "l", "dl", "MB", "B", "DB", "ML", "L", "DL" })
            {
                string val = node[surface]?.ToString()?.Trim()?.ToLower() ?? "";
                if (val == "yes" || val == "true" || val == "1" || val == "y" || val == "t" || val == "ye" || (int.TryParse(val, out int b) && b > 0)) return true;
            }
            return false;
        }

        private static int GetMaxValueFromSurfaces(JsonNode? node)
        {
            if (node == null) return 0;
            int max = 0;
            foreach (var s in new[] { "mb", "b", "db", "ml", "l", "dl", "MB", "B", "DB", "ML", "L", "DL" })
            {
                int val = ParseInt(node[s]?.ToString());
                if (val > max) max = val;
            }
            return max;
        }

        private static int ParseInt(string? val) => int.TryParse(val?.Trim(), out int r) ? r : 0;
        private static double ParseDouble(string? val) => double.TryParse(val?.Trim(), out double r) ? r : 0;

        private static bool ParseBoolSafe(JsonNode? n)
        {
            if (n == null) return false;
            string val = n.ToString().Trim().ToLower();
            return val == "true" || val == "yes" || val == "1" || val == "y" || val == "t" || val == "ye";
        }

        // نفس جملة الـ Explanation الأصلية بتاعتك عشان تطلع في الشاشة زي الصورة بالظبط
        private static string BuildExplanation(string diagnosis, List<ToothData> chart, bool hbl)
        {
            double bop = chart.Count(t => t.BleedingOnProbing) * 100.0 / chart.Count;
            return $"Analysis of {chart.Count} teeth shows max PD {chart.Max(t => t.ProbingDepth)}mm and BOP {bop:F1}%. Bone loss: {(hbl ? "present" : "absent")}. Consistent with {diagnosis}.";
        }
    }
}