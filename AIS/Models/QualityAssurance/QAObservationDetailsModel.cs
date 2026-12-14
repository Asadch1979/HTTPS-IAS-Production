using System.Collections.Generic;
namespace AIS.Models.QualityAssurance
{
    public sealed class QAObservationDetailsModel
    {
        public List<QaOriginalObservation> Originals { get; set; } = new();
        public List<string> AuditeeResponses { get; set; } = new();
        public List<string> AuditorRecommendations { get; set; } = new();
        public List<string> HeadComments { get; set; } = new();
        public List<string> QualityRecommendations { get; set; } = new();
        public List<string> QualityGists { get; set; } = new();
    }
}
