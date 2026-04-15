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
    public class ToothData
    {
        public int ToothNumber { get; set; }
        public int ProbingDepth { get; set; }
        public int Recession { get; set; }
        public bool BleedingOnProbing { get; set; }
        public int Mobility { get; set; }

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

        public string PlaqueLevel { get; set; } = "";
        public string CalculusSupra { get; set; } = "";
        public string CalculusSub { get; set; } = "";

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

    public class ExpertSystemEngine
    {
        public EngineResult AnalyzeCase(DepartmentDataDto input)
        {
            var result = new EngineResult();

            if (!string.IsNullOrWhiteSpace(input.PlaqueLevel))
                result.Reasons.Add($"Plaque Deposits: {input.PlaqueLevel}.");

            if (!string.IsNullOrWhiteSpace(input.CalculusSupra) || !string.IsNullOrWhiteSpace(input.CalculusSub))
                result.Reasons.Add($"Calculus -> Supragingival: {(string.IsNullOrWhiteSpace(input.CalculusSupra) ? "None" : input.CalculusSupra)}, Subgingival: {(string.IsNullOrWhiteSpace(input.CalculusSub) ? "None" : input.CalculusSub)}.");

            bool hasBoneLoss = input.HorizontalBoneLoss || input.VerticalBoneLoss || input.RadiographicBoneLossPercent > 0;
            int maxPD = input.Chart.Any() ? input.Chart.Max(t => t.ProbingDepth) : 0;

            bool hasDeepPockets = maxPD > 3;
            bool hasInterproximalAttachmentLoss = input.Chart.Any(t => t.MaxInterproximalCAL > 0);
            bool hasBuccalRecession = input.Chart.Any(t => t.BuccalRecession > 0);
            double bopPercentage = input.Chart.Count > 0 ? (input.Chart.Count(t => t.BleedingOnProbing) * 100.0 / input.Chart.Count) : 0;

            if (hasBoneLoss || (hasInterproximalAttachmentLoss && hasDeepPockets))
            {
                DiagnosePeriodontitis(result, input, maxPD);
            }
            else if (hasBuccalRecession)
            {
                DiagnoseMucogingivalDeformity(result, input);
            }
            else
            {
                DiagnoseGingivitis(result, maxPD, bopPercentage);
            }

            return result;
        }

        private void DiagnoseMucogingivalDeformity(EngineResult result, DepartmentDataDto input)
        {
            var worstTooth = input.Chart.Where(t => t.BuccalRecession > 0).OrderByDescending(t => t.BuccalRecession).FirstOrDefault();

            if (worstTooth == null) return;

            string rtClass = "RT1";

            if (worstTooth.MaxInterproximalCAL == 0)
                rtClass = "RT1";
            else if (worstTooth.MaxInterproximalCAL <= worstTooth.BuccalCAL)
                rtClass = "RT2";
            else
                rtClass = "RT3";

            result.PrimaryDiagnosis = $"Mucogingival Deformity - Gingival Recession ({rtClass})";
            // حماية عشان لو رقم السن مش موجود ميكتبش 0
            string toothInfo = worstTooth.ToothNumber > 0 ? $" at tooth #{worstTooth.ToothNumber}" : "";
            result.Reasons.Add($"Detected gingival recession ({worstTooth.BuccalRecession}mm){toothInfo} with no active periodontitis.");

            if (rtClass == "RT1") result.Reasons.Add("RT1: No interproximal attachment loss detected.");
            else if (rtClass == "RT2") result.Reasons.Add($"RT2: Interproximal CAL ({worstTooth.MaxInterproximalCAL}mm) is ≤ Buccal CAL ({worstTooth.BuccalCAL}mm).");
            else result.Reasons.Add($"RT3: Interproximal CAL ({worstTooth.MaxInterproximalCAL}mm) is > Buccal CAL ({worstTooth.BuccalCAL}mm).");

            var treatment = new List<string> {
                "Modify brushing technique",
                "Desensitizing agents if dentin hypersensitivity is present",
                "Polishing"
            };

            if (rtClass != "RT3")
            {
                treatment.Add("Consider Mucogingival Surgery for root coverage");
            }
            else
            {
                treatment.Add("Surgical root coverage is unpredictable (RT3); focus on maintenance");
            }

            result.TreatmentPlan = string.Join("|", treatment);
        }

        private void DiagnosePeriodontitis(EngineResult result, DepartmentDataDto input, int maxPD)
        {
            int maxCAL = input.Chart.Any() ? input.Chart.Max(t => Math.Max(t.MaxInterproximalCAL, t.BuccalCAL)) : 0;
            bool hasCriticalMobility = input.Chart.Any(t => t.Mobility >= 2);
            string stage = "Stage I";
            string grade = "Grade B";

            if (maxCAL >= 5 || input.RadiographicBoneLossPercent > 33 || maxPD >= 6 || input.VerticalBoneLoss) stage = "Stage III";
            else if (maxCAL >= 3 || input.RadiographicBoneLossPercent >= 15) stage = "Stage II";

            if (stage == "Stage III" && (input.TeethLostDueToPerio >= 5 || hasCriticalMobility)) stage = "Stage IV";

            double rblAgeRatio = input.Age > 0 ? input.RadiographicBoneLossPercent / (double)input.Age : 0;

            if (rblAgeRatio > 1.0 || input.CigarettesPerDay >= 10 || input.HbA1c >= 7.0 || input.DiabetesStatus == "Uncontrolled") grade = "Grade C";
            else if (rblAgeRatio < 0.25 && input.CigarettesPerDay == 0 && (input.DiabetesStatus == "None" || string.IsNullOrEmpty(input.DiabetesStatus))) grade = "Grade A";

            result.PrimaryDiagnosis = $"Periodontitis ({stage}, {grade})";
            result.Reasons.Add($"Assigned {stage} based on CAL {maxCAL}mm and Max PD {maxPD}mm.");

            var treatment = new List<string> {
                "Personalized Oral Hygiene Instructions (OHI)",
                "Phase I: Supragingival & Subgingival scaling and root planing (SRP)",
                "Polishing & Fluoride application",
                "Re-evaluation in 4-6 weeks"
            };

            if (stage == "Stage III" || stage == "Stage IV")
            {
                treatment.Add("Phase II: Consider Periodontal Surgery for residual pockets ≥ 5mm");
            }

            if (stage == "Stage IV")
            {
                treatment.Add("Occlusal adjustment / Splinting for mobile teeth");
            }

            result.TreatmentPlan = string.Join("|", treatment);
        }

        private void DiagnoseGingivitis(EngineResult result, int maxPD, double bopPercentage)
        {
            if (maxPD > 3)
            {
                result.PrimaryDiagnosis = "Gingival Enlargement / Pseudo-pockets";
                result.Reasons.Add($"Probing depth {maxPD}mm with no radiographic bone loss.");
                result.TreatmentPlan = "Evaluate systemic causes of enlargement|Supragingival scaling|Polishing|Follow up";
                return;
            }

            if (bopPercentage < 10)
            {
                result.PrimaryDiagnosis = "Clinical Periodontal Health";
                result.Reasons.Add($"BOP {bopPercentage:F1}% (< 10%) — within healthy threshold.");
                result.TreatmentPlan = "Maintain routine oral hygiene|Follow up";
            }
            else if (bopPercentage <= 30)
            {
                result.PrimaryDiagnosis = "Localized Plaque-Induced Gingivitis";
                result.Reasons.Add($"BOP {bopPercentage:F1}% (10–30%) — localized inflammation.");
                result.TreatmentPlan = "Supragingival scaling (Full arch)|Polishing|Follow up";
            }
            else
            {
                result.PrimaryDiagnosis = "Generalized Plaque-Induced Gingivitis";
                result.Reasons.Add($"BOP {bopPercentage:F1}% (> 30%) — generalized inflammation.");
                result.TreatmentPlan = "Supragingival scaling (Full arch)|Polishing|Follow up";
            }
        }
    }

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

        [HttpGet("{fileId:long}")]
        public async Task<IActionResult> AnalyzePatient(long fileId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var file = await _db.PatientFiles.Include(f => f.Student)
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId);

            if (file == null) return NotFound(new { Message = "File not found." });
            if (string.IsNullOrWhiteSpace(file.DepartmentData)) return BadRequest(new { Message = "No department data found." });

            JsonNode? root;
            try
            {
                root = JsonNode.Parse(file.DepartmentData);
            }
            catch (JsonException)
            {
                return BadRequest(new { Message = "Invalid department data format." });
            }

            var generalInfoNode = root?["generalInfo"] ?? root?["GeneralInfo"];
            int patientAge = ParseInt(generalInfoNode?["age"]?.ToString());

            var generalHealthNode = root?["generalHealth"] ?? root?["GeneralHealth"];
            int cigarettes = ParseInt(generalHealthNode?["cigarettesPerDay"]?.ToString());

            var radioNode = root?["radiographicInterpretation"] ?? root?["RadiographicInterpretation"];
            bool horizontalBoneLoss = ParseBoolSafe(radioNode?["horizontalBoneLoss"] ?? radioNode?["HorizontalBoneLoss"]);
            bool verticalBoneLoss = ParseBoolSafe(radioNode?["verticalBoneLoss"] ?? radioNode?["VerticalBoneLoss"]);
            double rblPercent = ParseDouble(radioNode?["radiographicBoneLossPercent"]?.ToString() ?? radioNode?["rblPercent"]?.ToString());

            int teethLost = ParseInt(root?["teeth"]?["Missed/Extracted"]?.ToString());

            var perioExamNode = root?["periodontalExamination"] ?? root?["PeriodontalExamination"] ?? root?["iodontalExamination"];
            string plaque = perioExamNode?["hygiene"]?["depositsPlaque"]?.ToString() ?? perioExamNode?["plaque"]?.ToString() ?? "";
            string calcSupra = perioExamNode?["calculus"]?["supragingival"]?.ToString() ?? "";
            string calcSub = perioExamNode?["calculus"]?["subgingival"]?.ToString() ?? "";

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

                // حماية رقم السن
                int toothNum = 0;
                if (toothNode?["toothNumber"] != null)
                {
                    // السن ممكن يتبعت كـ string أو int
                    int.TryParse(toothNode["toothNumber"]?.ToString(), out toothNum);
                }

                chart.Add(new ToothData
                {
                    ToothNumber = toothNum,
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

            var dtoInput = new DepartmentDataDto
            {
                Age = patientAge,
                CigarettesPerDay = cigarettes,
                HorizontalBoneLoss = horizontalBoneLoss,
                VerticalBoneLoss = verticalBoneLoss,
                RadiographicBoneLossPercent = rblPercent,
                TeethLostDueToPerio = teethLost,
                PlaqueLevel = plaque,
                CalculusSupra = calcSupra,
                CalculusSub = calcSub,
                Chart = chart
            };

            var rawResult = _engine.AnalyzeCase(dtoInput);

            string safeTitle = string.IsNullOrWhiteSpace(rawResult.PrimaryDiagnosis) ? "Unknown Diagnosis" : rawResult.PrimaryDiagnosis;
            string safeJustification = string.IsNullOrWhiteSpace(string.Join(" ", rawResult.Reasons)) ? "No justification provided." : string.Join(" ", rawResult.Reasons);
            var safeTreatment = string.IsNullOrWhiteSpace(rawResult.TreatmentPlan) ? new List<string> { "Consult Specialist" } : rawResult.TreatmentPlan.Split('|').Select(s => s.Trim()).ToList();

            return Ok(new DssFinalResponse
            {
                Patient = new DssPatientDto { Name = file.PatientName ?? "Unknown" },
                Diagnosis = new DssDiagnosisDto
                {
                    Title = safeTitle,
                    Explanation = BuildExplanation(safeTitle, chart, horizontalBoneLoss)
                },
                Justification = safeJustification,
                RecommendedTreatment = safeTreatment
            });
        }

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

        private static string BuildExplanation(string diagnosis, List<ToothData> chart, bool hbl)
        {
            double bop = chart.Count(t => t.BleedingOnProbing) * 100.0 / chart.Count;
            int maxPd = chart.Any() ? chart.Max(t => t.ProbingDepth) : 0;
            return $"Analysis of {chart.Count} teeth shows max PD {maxPd}mm and BOP {bop:F1}%. Bone loss: {(hbl ? "present" : "absent")}. Consistent with {diagnosis}.";
        }
    }
}