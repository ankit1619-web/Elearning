using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Manikalearning.Application.Interface
{
    public interface IQuestionAudioStorage
    {
        bool IsValid(IFormFile file, out string error);
        Task<string> SaveAsync(IFormFile file, CancellationToken ct);
        void Delete(string? fileName);
        string? PhysicalPath(string? fileName);
        string ContentType(string fileName);
    }
}
