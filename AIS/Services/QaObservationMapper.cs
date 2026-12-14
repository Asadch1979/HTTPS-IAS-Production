using AIS.Models.QualityAssurance;
using System.Linq;
namespace AIS.Services
{
    public static class QaObservationMapper
    {
        public static QaObservationDetail Map(QAObservationDetailsModel source)
        {
            return new QaObservationDetail
            {
                Originals = source.Originals,
                AuditeeResponses = source.AuditeeResponses.Select(ParaDisplayHtml.Sanitize).ToList(),
                AuditorRecommendations = source.AuditorRecommendations.Select(ParaDisplayHtml.Sanitize).ToList(),
                HeadComments = source.HeadComments.Select(ParaDisplayHtml.Sanitize).ToList(),
                QualityRecommendations = source.QualityRecommendations.Select(ParaDisplayHtml.Sanitize).ToList(),
                QualityGists = source.QualityGists.Select(ParaDisplayHtml.Sanitize).ToList()
            };
        }
    }
}
