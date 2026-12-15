using AIS.Models.SM;
using System.Collections.Generic;

namespace AIS.Models.QualityAssurance
{
    public sealed class QAMonitoringGrid
    {
        public List<ListOfSamplesModel> Samples { get; set; }
        public List<ExceptionMonitorModel> Exceptions { get; set; }
    }

    public sealed class QAMonitoringDetail
    {
        public int? Sample { get; set; }
        public int? Report { get; set; }
        public string Title { get; set; }
        public List<BiometSamplingModel> Accounts { get; set; }
        public List<LoanCaseSampleModel> Loans { get; set; }
        public DynamicReportResult Exceptions { get; set; }
    }

    public sealed class QARecordDetail
    {
        public List<AccountTransactionSampleModel> AccountTransactions { get; set; }
        public List<LoanCaseSampleTransactionsModel> LoanTransactions { get; set; }
        public List<LoanCaseSampleDocumentsModel> LoanDocuments { get; set; }
        public List<AccountDocumentBiometSamplingModel> AccountDocuments { get; set; }
    }

    public sealed class QACheckingRow
    {
        public QAAuditObservationModel Observation { get; set; }
        public string Title { get; set; }
        public string PreConcluding { get; set; }
    }

    public sealed class QACheckingSupport
    {
        public List<ObservationResponsiblePPNOModel> Officials { get; set; }
        public List<AuditeeResponseEvidenceModel> Evidence { get; set; }
    }
}
