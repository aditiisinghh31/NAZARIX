using Nazarix.Application.DTOs;

namespace Nazarix.Application.Abstractions;

public interface IEvidencePdfReportGenerator
{
    byte[] Generate(EvidenceReportDocumentModel model);
}
