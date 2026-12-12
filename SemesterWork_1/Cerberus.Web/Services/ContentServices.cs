using System.Globalization;
using Cerberus.Web.Models;
using Cerberus.Web.Repositories;

namespace Cerberus.Web.Services;

public class RuleService
{
    private readonly IRuleSectionRepository rules;

    public RuleService(IRuleSectionRepository rules)
    {
        this.rules = rules;
    }

    public Task<IReadOnlyList<RuleSection>> GetAllAsync() => rules.GetOrderedAsync();

    public async Task<RuleSection?> GetAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await rules.GetByIdAsync(id);
    }

    public static ServiceResult Validate(string? title, string? content, string? sortOrder, out RuleSection section)
    {
        var result = new ServiceResult();
        section = new RuleSection
        {
            Title = (title ?? "").Trim(),
            Content = HtmlSanitizer.Sanitize(content).Trim()
        };

        if (section.Title.Length == 0)
        {
            result.AddError("Title", "Введите заголовок");
        }
        else if (section.Title.Length > 150)
        {
            result.AddError("Title", "Заголовок не длиннее 150 символов");
        }

        // Пустой параграф из редактора содержит HTML, но после удаления тегов текста в нём нет.
        if (HtmlSanitizer.ToPlainText(section.Content).Length == 0)
        {
            result.AddError("Content", "Раздел не может быть пустым");
        }
        else if (section.Content.Length > 50_000)
        {
            result.AddError("Content", "Слишком длинный текст раздела");
        }

        bool isInteger = int.TryParse(sortOrder, NumberStyles.Integer, CultureInfo.InvariantCulture, out int order);
        if (isInteger && order >= 0 && order <= 10000)
        {
            section.SortOrder = order;
        }
        else
        {
            result.AddError("SortOrder", "Порядок — целое число от 0 до 10000");
        }

        return result;
    }

    public async Task<ServiceResult> SaveAsync(int? id, string? title, string? content, string? sortOrder)
    {
        ServiceResult result = Validate(title, content, sortOrder, out RuleSection section);

        if (!result.Success)
        {
            return result;
        }

        if (id.HasValue)
        {
            if (!await rules.UpdateAsync(id.Value, section))
            {
                return result.AddError("Title", "Раздел не найден — возможно, его уже удалили");
            }

            result.Id = id.Value;
        }
        else
        {
            result.Id = await rules.AddAsync(section);
        }

        return result;
    }

    public Task<bool> DeleteAsync(int id) => rules.DeleteAsync(id);
}
