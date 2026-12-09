using Manikalearning.Application.DTOs;
using Manikalearning.Application.Features.Commands.Assessments.Passages;
using Manikalearning.Application.Features.Commands.Assessments.Questions;
using Manikalearning.Application.Features.Commands.Assessments.Sections;
using Manikalearning.Application.Features.Commands.Assessments.Subtopics;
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
    public class QuestionsController : Controller
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IMediator _mediator;
        private readonly IViewRenderService _viewRender;
        private readonly ITranslationService _translationService;
        private readonly IQuestionAudioStorage _audio;
        public QuestionsController(IMediator mediator, IWebHostEnvironment webHostEnvironment, IViewRenderService viewRender, ITranslationService translationService, IQuestionAudioStorage audio)
        {
            _audio = audio;
            _webHostEnvironment = webHostEnvironment;
            _mediator = mediator;
            _viewRender = viewRender;
            _translationService = translationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(Guid? topicId = null, Guid? subTopicId = null, string search = "")
        {
            var response = await _mediator.Send(new GetQuestionsQuery(topicId, subTopicId, search));
            var questions = response.IsSuccess ? response.Data : new List<QuestionDto>();

            ViewData["TopicId"] = topicId;
            ViewData["SubTopicId"] = subTopicId;
            ViewData["SearchTerm"] = search;

            return View(questions);
        }
         
        [HttpGet("Create")]
        public async Task<IActionResult> Create(Guid? topicId = null, Guid? subTopicId = null)
        {
            var viewModel = new QuestionViewModel
            {
                TopicId = topicId == Guid.Empty ? null : topicId,
                SubTopicId = subTopicId == Guid.Empty ? null : subTopicId
            };

            await PopulateDropdowns(viewModel);
            return View("CreateUpdate", viewModel);
        }
         
        [HttpGet("Edit/{id:guid}")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var response = await _mediator.Send(new GetQuestionByIdQuery(id));
            if (!response.IsSuccess || response.Data == null)
                return NotFound();

            var q = response.Data;
            var viewModel = new QuestionViewModel
            {
                QuestionId = q.QuestionId,
                SubjectId = q.SubjectId,
                SectionId = q.SectionId,
                TopicId = q.TopicId,
                SubTopicId = q.SubTopicId,
                ExamId = q.ExamId,
                PaperId = q.PaperId,
                PassageId = q.PassageId,
                QuestionType = q.QuestionType,
                AudioUrl = q.AudioUrl,

                QuestionText = q.QuestionText,
                QuestionTextHindi = q.QuestionTextHindi,
                Explanation = q.Explanation,
                ExplanationHindi = q.ExplanationHindi,
                ShortExplanation = q.ShortExplanation,
                ShortExplanationHindi = q.ShortExplanationHindi,

                Difficulty = q.Difficulty,
                Marks = q.Marks,
                NegativeMarks = q.NegativeMarks,
                IsPYQ = q.IsPYQ,
                PYQYear = q.PYQYear,
                PYQSession = q.PYQSession,
                SourceName = q.SourceName,
                IsApproved = q.IsApproved,
                IsActive = q.IsActive,

                Options = q.Options.Select(o => new QuestionOptionViewModel
                {
                    OptionId = o.OptionId,
                    OptionLabel = o.OptionLabel,
                    OptionText = o.OptionText,
                    OptionTextHindi = o.OptionTextHindi,
                    IsCorrect = o.IsCorrect,
                    DisplayOrder = o.DisplayOrder
                }).ToList()
            };

            await PopulateDropdowns(viewModel);
            return View("CreateUpdate", viewModel);
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(QuestionViewModel model, CancellationToken ct)
        {
            string? newAudio = null;

            if (model.AudioFile is { Length: > 0 })
            {
                if (!_audio.IsValid(model.AudioFile, out var err))
                    ModelState.AddModelError(nameof(model.AudioFile), err);
            }

            if (!ModelState.IsValid)
                return ValidationFail();

            if (model.AudioFile is { Length: > 0 })
            {
                newAudio = await _audio.SaveAsync(model.AudioFile, ct);
                model.AudioUrl = newAudio;
            }

            var response = await _mediator.Send(model.ToCreateCommand(), ct);

            if (!response.IsSuccess && newAudio != null)
                _audio.Delete(newAudio);                     

            return Json(response);
        }

        [HttpPost("Edit")]
        [ValidateAntiForgeryToken]
        [Route("Admin/Questions/Edit/{id:guid}")]
        public async Task<IActionResult> Edit(QuestionViewModel model, CancellationToken ct)
        {
            if (model.AudioFile is { Length: > 0 })
            {
                if (!_audio.IsValid(model.AudioFile, out var err))
                    ModelState.AddModelError(nameof(model.AudioFile), err);
            }

            if (!ModelState.IsValid)
                return ValidationFail();
             
            var existing = await _mediator.Send(new GetQuestionByIdQuery(model.QuestionId), ct);
            var oldAudio = existing.Data?.AudioUrl;
            model.AudioUrl = oldAudio;

            string? newAudio = null;
            if (model.AudioFile is { Length: > 0 })
            {
                newAudio = await _audio.SaveAsync(model.AudioFile, ct);
                model.AudioUrl = newAudio;
            }
            else if (model.RemoveAudio)
            {
                model.AudioUrl = null;
            }

            var response = await _mediator.Send(model.ToUpdateCommand(), ct);

            if (response.IsSuccess)
            {
                if (oldAudio != model.AudioUrl) _audio.Delete(oldAudio);   
            }
            else if (newAudio != null)
            {
                _audio.Delete(newAudio);
            }

            return Json(response);
        }
         
        [HttpGet("GetAudio")]
        public IActionResult GetAudio(string fileName)
        {
            var path = _audio.PhysicalPath(fileName);
            if (path == null || !System.IO.File.Exists(path)) return NotFound();
            return PhysicalFile(path, _audio.ContentType(path), enableRangeProcessing: true);
        }

        [HttpPost("Delete/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var response = await _mediator.Send(new DeleteQuestionCommand(id));
            return Json(response);
        }

        private IActionResult ValidationFail()
        {
            var message = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct());

            return Json(new { isSuccess = false, message = string.IsNullOrWhiteSpace(message) ? "Please check the form." : message });
        }

        private async Task PopulateDropdowns(QuestionViewModel model)
        {
            var subjects = await _mediator.Send(new GetSubjectsLookupQuery());
            var sections = await _mediator.Send(new GetSectionsLookupQuery(model.SubjectId ?? Guid.Empty));
            var topics = await _mediator.Send(new GetTopicsLookupQuery(model.SectionId ?? Guid.Empty));
            var subtopics = await _mediator.Send(new GetSubTopicsLookupQuery(model.TopicId ?? Guid.Empty));
            var passages = await _mediator.Send(new GetPassagesLookupQuery(model.TopicId ?? Guid.Empty));

            model.SubjectsList = subjects.Data?.Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToList() ?? new();
            model.SectionsList = sections.Data?.Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToList() ?? new();
            model.TopicsList = topics.Data?.Select(t => new SelectListItem(t.Name, t.Id.ToString())).ToList() ?? new();
            model.SubTopicsList = subtopics.Data?.Select(st => new SelectListItem(st.Name, st.Id.ToString())).ToList() ?? new();
            model.PassagesList = passages.Data?.Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToList() ?? new();
        }

        [HttpGet("GetSections")]
        public async Task<IActionResult> GetSections(Guid subjectId)
        {
            if (subjectId == Guid.Empty)
                return Json(Enumerable.Empty<object>());

            var result = await _mediator.Send(new GetSectionsLookupQuery(subjectId));
            var sections = result.Data?.Select(s => new { id = s.Id, name = s.Name }) ?? Enumerable.Empty<object>();

            return Json(sections);
        }

        [HttpGet("GetTopics")]
        public async Task<IActionResult> GetTopics(Guid sectionId)
        {
            if (sectionId == Guid.Empty)
                return Json(Enumerable.Empty<object>());

            var result = await _mediator.Send(new GetTopicsLookupQuery(sectionId));
            var topics = result.Data?.Select(t => new { id = t.Id, name = t.Name }) ?? Enumerable.Empty<object>();

            return Json(topics);
        }

        [HttpGet("GetSubTopics")]
        public async Task<IActionResult> GetSubTopics(Guid topicId)
        {
            if (topicId == Guid.Empty)
                return Json(Enumerable.Empty<object>());

            var result = await _mediator.Send(new GetSubTopicsLookupQuery(topicId));
            var subTopics = result.Data?.Select(st => new { id = st.Id, name = st.Name }) ?? Enumerable.Empty<object>();

            return Json(subTopics);
        }

        [HttpGet("GetPassages")]
        public async Task<IActionResult> GetPassages(Guid topicId)
        {
            if (topicId == Guid.Empty)
                return Json(Enumerable.Empty<object>());

            var result = await _mediator.Send(new GetPassagesLookupQuery(topicId));
            var passages = result.Data?.Select(p => new { id = p.Id, name = p.Name }) ?? Enumerable.Empty<object>();

            return Json(passages);
        }

        [HttpPost("AutoTranslate")]
        public async Task<IActionResult> AutoTranslate(string text, string targetLang = "hi")
        {
            if (string.IsNullOrWhiteSpace(text))
                return Json(new { translatedText = "" });

            try
            {
                string translated = await _translationService.TranslateAsync(text, targetLang);

                string translatedText = translated;

                return Json(new { translatedText });
            }
            catch (Exception ex)
            {
                return Json(new { translatedText = "", error = ex.Message });
            }
        }

    }
}