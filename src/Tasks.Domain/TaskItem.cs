using Tasks.Domain.Common.Errors;
using Tasks.Domain.Common.Results;

namespace Tasks.Domain;

public sealed class TaskItem
{
    public const short MaxDescriptionLength = 300;
    public const short MinDescriptionLength = 5;
    
    public Guid Id { get; private init; }
    public ulong CreatorId { get; private init; }
    public bool IsDone { get; private set; }
    public string Description { get; private set; } = "Sem descrição.";
    public RowVersion Version { get; private set; }

    private TaskItem() {}

    public static Result<TaskItem, InvalidData> Create(string description, ulong creatorId)
    {
        if (IsDescriptionInvalid(description)) return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);
        if (creatorId is 0) return new InvalidData(ErrorMessages.CreatorIdIs0Message);
        
        return new TaskItem
        {
            Id = Guid.CreateVersion7(),
            CreatorId = creatorId,
            IsDone = false,
            Description = description,
            Version = new RowVersion(0)
        };
    }

    public Result<Unit, InvalidData> ChangeDescription(string newDescription)
    {
        if (IsDescriptionInvalid(newDescription)) return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);

        Description = newDescription;
        return new Unit();
    }

    public Unit Complete()
    {
        IsDone = true;
        return new Unit();
    }

    public static bool IsDescriptionInvalid(string description)
    {
        if (string.IsNullOrWhiteSpace(description)) return true;
        
        return description.Length is < MinDescriptionLength or > MaxDescriptionLength;
    }
}