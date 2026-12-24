using Manikalearning.Application.DTOs;
using Manikalearning.Application.Features.Commands.Assessments.CourseLecture;
using Manikalearning.Application.Features.Commands.Assessments.Coursesection;
using Manikalearning.Application.Features.Commands.Assessments.Topics;
using Manikalearning.Application.Interface;
using Manikalearning.Web.Areas.Admin.ViewModels;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Manikalearning.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "SuperAdmin, Admin")]
    [Route("Admin/[controller]")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class CourseLecturesController : Controller
    { 
        private const long MaxUploadBytes = 1024L * 1024 * 1024;

        private readonly IFileStorageService _fileService;
        private readonly IMediator _mediator;

        public CourseLecturesController(IMediator mediator, IFileStorageService fileService)
        {
            _mediator = mediator;
            _fileService = fileService;
        }

        [HttpGet("{sectionId:guid}")]
        [HttpGet("Index/{sectionId:guid}")]
        public async Task<IActionResult> Index(Guid sectionId)
        {
            var lecturesResponse = await _mediator.Send(new GetCourseLecturesBySectionIdQuery(sectionId));
            var lectures = lecturesResponse.IsSuccess ? lecturesResponse.Data : new List<CourseLectureDto>();

            var sectionResponse = await _mediator.Send(new GetCourseSectionByIdQuery(sectionId));
            if (sectionResponse.IsSuccess && sectionResponse.Data != null)
            {
                ViewData["SectionTitle"] = sectionResponse.Data.SectionName;
                ViewData["CourseId"] = sectionResponse.Data.CourseId;
            }

            ViewData["SectionId"] = sectionId;
            return View(lectures ?? new());
        }

        [HttpGet("Create/{sectionId:guid}")]
        public async Task<IActionResult> Create(Guid sectionId)
        {
            var sectionResponse = await _mediator.Send(new GetCourseSectionByIdQuery(sectionId));
             
            var topicsLookup = await _mediator.Send(new GetTopicsLookupQuery(Guid.Empty));
            var topics = topicsLookup.IsSuccess ? topicsLookup.Data : new List<LookupDto>();
            
            var viewModel = new CourseLectureViewModel
            {
                CourseSectionId = sectionId,
                SectionName=sectionResponse.Data.SectionName,
                DisplayOrder = 1,
                IsActive = true,
                Topics = topics.Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name
                }).ToList()
            };
            return View("CreateUpdateLecture", viewModel);
        }

        [HttpGet("Edit/{id:guid}")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var response = await _mediator.Send(new GetCourseLectureByIdQuery(id));
            if (!response.IsSuccess || response.Data == null)
                return BadRequest(response.Message);

            var topicsLookup = await _mediator.Send(new GetTopicsLookupQuery(Guid.Empty));
            var topics = topicsLookup.IsSuccess ? topicsLookup.Data : new List<LookupDto>();

            var viewModel = new CourseLectureViewModel
            {
                LectureId = response.Data.LectureId,
                CourseSectionId = response.Data.CourseSectionId,
                SectionName = response.Data.SectionName,
                Title = response.Data.LectureTitle,
                VideoUrl = response.Data.VideoUrl,
                PdfUrl = response.Data.NotesUrl,
                Notes = response.Data.Notes ?? "",
                DurationInMinutes = response.Data.VideoDurationSeconds ?? 0,
                DisplayOrder = response.Data.DisplayOrder,
                IsPreview = response.Data.IsFreePreview,
                IsActive = response.Data.IsPublished,
                TopicId = response.Data.TopicId,
                Topics = topics.Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name
                }).ToList()
            };

            return View("CreateUpdateLecture", viewModel);
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public async Task<IActionResult> Create(CourseLectureViewModel model)
        { 
            if (!ModelState.IsValid)
                return ValidationFail();

            try
            {
                if (model.PdfFile != null && model.PdfFile.Length > 0)
                {
                    string savedPdfFileName = await _fileService.SaveFileAsync(model.PdfFile, "Pdfs");
                    model.PdfUrl = $"/Admin/CourseLectures/GetMedia/{savedPdfFileName}/Pdfs";
                }

                if (model.VideoFile != null && model.VideoFile.Length > 0)
                {
                    string savedVideoFileName = await _fileService.SaveFileAsync(model.VideoFile, "Videos");
                    model.VideoUrl = $"/Admin/CourseLectures/GetMedia/{savedVideoFileName}/Videos";
                }

                var response = await _mediator.Send(model.ToCreateCommand());
                return Json(response);
            }
            catch (Exception ex)
            {
                return Json(ResponseDto<bool>.Failure($"Could not save the lecture: {ex.Message}"));
            }
        }

        [HttpPost("Edit")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public async Task<IActionResult> Edit(CourseLectureViewModel model)
        {
            if (!ModelState.IsValid)
                return ValidationFail();

            try
            {
                if (model.PdfFile != null && model.PdfFile.Length > 0)
                {
                    string savedPdfFileName = await _fileService.SaveFileAsync(model.PdfFile, "Pdfs");
                    model.PdfUrl = $"/{savedPdfFileName}/Pdfs";
                }

                if (model.VideoFile != null && model.VideoFile.Length > 0)
                {
                    string savedVideoFileName = await _fileService.SaveFileAsync(model.VideoFile, "Videos");
                    model.VideoUrl = $"/{savedVideoFileName}/Videos";
                }

                var response = await _mediator.Send(model.ToUpdateCommand());
                return Json(response);
            }
            catch (Exception ex)
            {
                return Json(ResponseDto<bool>.Failure($"Could not save the lecture: {ex.Message}"));
            }
        }
         
        private IActionResult ValidationFail()
        {
            var errors = ModelState
                .Where(kv => kv.Value != null && kv.Value.Errors.Count > 0)
                .SelectMany(kv => kv.Value!.Errors.Select(e =>
                    string.IsNullOrWhiteSpace(e.ErrorMessage) ? $"{kv.Key}: invalid value" : e.ErrorMessage))
                .Distinct()
                .ToList();

            return Json(new
            {
                isSuccess = false,
                message = errors.Count > 0 ? string.Join(" ", errors) : "Please check the form."
            });
        }

        [HttpPost("UploadMedia")]
        public async Task<IActionResult> UploadMedia(IFormFile file, string mediaType)
        {
            try
            {
                string savedFileName = await _fileService.SaveFileAsync(file, mediaType);
                return Ok(new { success = true, fileName = savedFileName });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("GetMedia")]
        [Authorize]
        public IActionResult GetMedia([FromQuery] string fileName, [FromQuery] string mediaType = "pdfs")
        {
            if (string.IsNullOrEmpty(fileName)) return BadRequest("File name is required.");

            var filePath = _fileService.GetFilePath(fileName, mediaType);

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("Requested media file does not exist.");
            }

            var contentType = mediaType.Equals("pdfs", StringComparison.OrdinalIgnoreCase)
                ? "application/pdf"
                : "video/mp4";

            Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");

            return PhysicalFile(filePath, contentType, enableRangeProcessing: true);
        }

        [HttpPost("Delete/{id:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var response = await _mediator.Send(new DeleteCourseLectureCommand(id));
            return Json(response);
        }
    }
}