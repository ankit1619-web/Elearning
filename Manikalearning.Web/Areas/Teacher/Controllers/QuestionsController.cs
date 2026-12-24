using Manikalearning.Application.Features.Handlers.Teacher;
using Manikalearning.Application.Interface;
using Manikalearning.Web.Areas.Teacher.ViewModels;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Manikalearning.Web.Areas.Teacher.Controllers
{
    [Route("Teacher/[controller]")]
    public class QuestionsController : TeacherBaseController
    {
        private const long MaxAudioUpload = 20_971_520;  
        private readonly ITranslationService _translationService;
        private readonly IQuestionAudioStorage _audio;

        public QuestionsController(
            IMediator mediator,
            ITranslationService translationService,
            IQuestionAudioStorage audio) : base(mediator)
        {
            _translationService = translationService;
            _audio = audio;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            ViewData["Search"] = search;
            return View(await Mediator.Send(new GetTeacherQuestionsQuery(TeacherId, search, null, page)));
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create()
            => View("CreateUpdate", await BuildVm(new TeacherQuestionForm()));

        [HttpGet("Edit/{id:guid}")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var form = await Mediator.Send(new GetTeacherQuestionFormQuery(TeacherId, id));
            return form == null ? NotFound() : View("CreateUpdate", await BuildVm(form));
        }

        [HttpPost("Save")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxAudioUpload)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxAudioUpload)]
        public async Task<IActionResult> Save(
            TeacherQuestionForm form,
            IFormFile? audioFile,
            bool removeAudio = false,
            CancellationToken ct = default)
        {
            string? newAudio = null;
            string? oldAudio = form.AudioUrl;

            if (audioFile is { Length: > 0 })
            {
                if (!_audio.IsValid(audioFile, out var err))
                    return Json(TeacherActionResult.Fail("Audio: " + err));

                newAudio = await _audio.SaveAsync(audioFile, ct);
                form.AudioUrl = newAudio;
            }
            else if (removeAudio)
            {
                form.AudioUrl = null;
            }

            var result = await Mediator.Send(new SaveTeacherQuestionCommand(TeacherId, form), ct);

            if (result.IsSuccess)
            {
                if (!string.IsNullOrWhiteSpace(oldAudio) && oldAudio != form.AudioUrl)
                    _audio.Delete(oldAudio);
            }
            else if (newAudio != null)
            {
                _audio.Delete(newAudio);
            }

            return Json(result);
        }

        [HttpGet("GetAudio")]
        public IActionResult GetAudio(string fileName)
        {
            var path = _audio.PhysicalPath(fileName);
            if (path == null || !System.IO.File.Exists(path)) return NotFound();
            return PhysicalFile(path, _audio.ContentType(path), enableRangeProcessing: true);
        }

        [HttpPost("Delete/{id:guid}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
            => Json(await Mediator.Send(new DeleteTeacherQuestionCommand(TeacherId, id)));

        private async Task<QuestionFormViewModels> BuildVm(TeacherQuestionForm form)
        {
            var vm = new QuestionFormViewModels { Form = form };
            vm.Subjects = await Mediator.Send(new GetTeacherLookupQuery(LookupKind.Subjects));
            vm.Passages = await Mediator.Send(new GetTeacherLookupQuery(LookupKind.Passages));
            if (form.PickSubjectId != null)
                vm.Sections = await Mediator.Send(new GetTeacherLookupQuery(LookupKind.Sections, form.PickSubjectId));
            if (form.PickSectionId != null)
                vm.Topics = await Mediator.Send(new GetTeacherLookupQuery(LookupKind.Topics, form.PickSectionId));
            if (form.TopicId != null)
                vm.SubTopics = await Mediator.Send(new GetTeacherLookupQuery(LookupKind.SubTopics, form.TopicId));
            return vm;
        }

        [HttpPost("AutoTranslate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AutoTranslate(string text, string targetLang = "hi")
        {
            if (string.IsNullOrWhiteSpace(text))
                return Json(new { translatedText = "" });

            try
            {
                string translated = await _translationService.TranslateAsync(text, targetLang);
                return Json(new { translatedText = translated });
            }
            catch (Exception ex)
            {
                return Json(new { translatedText = "", error = ex.Message });
            }
        }
    }
}