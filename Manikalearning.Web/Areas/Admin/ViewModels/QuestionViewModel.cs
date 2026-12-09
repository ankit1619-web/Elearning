using Manikalearning.Application.DTOs;
using Manikalearning.Application.Features.Commands.Assessments.Questions;
using Manikalearning.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Manikalearning.Web.Areas.Admin.ViewModels
{
    public class QuestionViewModel
    {
        public Guid QuestionId { get; set; }

        public Guid? SubjectId { get; set; }

        public Guid? SectionId { get; set; }

        public Guid? TopicId { get; set; }
        public Guid? SubTopicId { get; set; }
        public Guid? ExamId { get; set; }
        public Guid? PaperId { get; set; }
        public Guid? PassageId { get; set; }

        public QuestionType QuestionType { get; set; }
        public DifficultyLevel Difficulty { get; set; }

        [Required(ErrorMessage = "Question text is required.")]
        public string QuestionText { get; set; } = string.Empty;
        public string? QuestionTextHindi { get; set; }
        public string? Explanation { get; set; }
        public string? ExplanationHindi { get; set; }
        public string? ShortExplanation { get; set; }
        public string? ShortExplanationHindi { get; set; }

        // Question audio
        public string? AudioUrl { get; set; }              // saved file name (controller set karta hai)
        public IFormFile? AudioFile { get; set; }          // naya upload
        public bool RemoveAudio { get; set; }              // current audio hatao

        // Radio button (single-correct) se aata hai
        public int? CorrectOptionIndex { get; set; }

        [Range(0, 100)]
        public decimal Marks { get; set; } = 1.0m;

        [Range(0, 100)]
        public decimal NegativeMarks { get; set; } = 0.25m;

        public bool IsPYQ { get; set; }
        public int? PYQYear { get; set; }
        public string? PYQSession { get; set; }
        public string? SourceName { get; set; }

        public bool IsApproved { get; set; } = true;
        public bool IsActive { get; set; } = true;

        // Dynamic Options
        public List<QuestionOptionViewModel> Options { get; set; } = new List<QuestionOptionViewModel>();

        // Dropdown Lists
        public List<SelectListItem> SubjectsList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> SectionsList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> TopicsList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> SubTopicsList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> PassagesList { get; set; } = new List<SelectListItem>();

        // Radio (MCQ) me sirf CorrectOptionIndex post hota hai: usse IsCorrect set karke options map karo.
        // (MSQ me checkbox se Options[i].IsCorrect khud aata hai, CorrectOptionIndex null rehta hai.)
        private List<QuestionOptionDto> MapOptions()
        {
            if (CorrectOptionIndex.HasValue)
            {
                for (int i = 0; i < Options.Count; i++)
                    Options[i].IsCorrect = i == CorrectOptionIndex.Value;
            }

            return Options.Select(o => new QuestionOptionDto
            {
                OptionId = o.OptionId,
                OptionLabel = o.OptionLabel,
                OptionText = o.OptionText,
                OptionTextHindi = o.OptionTextHindi,
                IsCorrect = o.IsCorrect,
                DisplayOrder = o.DisplayOrder
            }).ToList();
        }

        public CreateQuestionCommand ToCreateCommand() => new()
        {
            SubjectId = SubjectId,
            SectionId = SectionId,
            TopicId = TopicId,
            SubTopicId = SubTopicId,
            ExamId = ExamId,
            PaperId = PaperId,
            PassageId = PassageId,
            QuestionType = QuestionType,
            QuestionText = QuestionText,
            QuestionTextHindi = QuestionTextHindi,
            Explanation = Explanation,
            ExplanationHindi = ExplanationHindi,
            ShortExplanation = ShortExplanation,
            ShortExplanationHindi = ShortExplanationHindi,
            AudioUrl = AudioUrl,
            Difficulty = Difficulty,
            Marks = Marks,
            NegativeMarks = NegativeMarks,
            IsPYQ = IsPYQ,
            PYQYear = PYQYear,
            PYQSession = PYQSession,
            SourceName = SourceName,
            IsApproved = IsApproved,
            IsActive = IsActive,
            Options = MapOptions()
        };

        public UpdateQuestionCommand ToUpdateCommand() => new()
        {
            QuestionId = QuestionId,
            CorrectOptionIndex = CorrectOptionIndex,
            SubjectId = SubjectId,
            SectionId = SectionId,
            TopicId = TopicId,
            SubTopicId = SubTopicId,
            ExamId = ExamId,
            PaperId = PaperId,
            PassageId = PassageId,
            QuestionType = QuestionType,
            QuestionText = QuestionText,
            QuestionTextHindi = QuestionTextHindi,
            Explanation = Explanation,
            ExplanationHindi = ExplanationHindi,
            ShortExplanation = ShortExplanation,
            ShortExplanationHindi = ShortExplanationHindi,
            AudioUrl = AudioUrl,
            Difficulty = Difficulty,
            Marks = Marks,
            NegativeMarks = NegativeMarks,
            IsPYQ = IsPYQ,
            PYQYear = PYQYear,
            PYQSession = PYQSession,
            SourceName = SourceName,
            IsApproved = IsApproved,
            IsActive = IsActive,
            Options = MapOptions()
        };
    }
    public class QuestionOptionViewModel
    {
        public Guid OptionId { get; set; }
        public string OptionLabel { get; set; } = "A";

        [Required(ErrorMessage = "Option text is required.")]
        public string OptionText { get; set; } = string.Empty;
        public string? OptionTextHindi { get; set; }
        public bool IsCorrect { get; set; }
        public int DisplayOrder { get; set; } = 1;
    }
}