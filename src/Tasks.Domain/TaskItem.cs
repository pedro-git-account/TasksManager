using Tasks.Domain.Common.Error;
using Tasks.Domain.Common.Result;

namespace Tasks.Domain;

public sealed class TaskItem
{
    public const short MaxDescriptionLength = 300;
    public const short MinDescriptionLength = 5;
    
    public Guid Id { get; private init; }
    public ulong CreatorId { get; private set; }
    public bool IsDone { get; private set; }
    public string Description { get; private set; }

    public TaskItem(string description, ulong creatorId)
    {
        ArgumentNullException.ThrowIfNull(description);
        if (IsDescriptionInvalid(description)) throw new ArgumentException(ErrorMessages.InvalidDescriptionLengthMessage);
        if (creatorId is 0) throw new ArgumentException($"{nameof(creatorId)} é 0.");

        CreatorId = creatorId;
        Description = description;
        Id = Guid.CreateVersion7();
    }

    public Result<Unit, InvalidData> ChangeDescription(string newDescription)
    {
        if (IsDescriptionInvalid(newDescription)) return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);

        Description = newDescription;
        return new Unit();
    }

    public Result<Unit, Conflict> Complete()
    {
        if (IsDone) return new Conflict("A tarefa já foi completada");

        IsDone = true;
        return new Unit();
    }

    public static bool IsDescriptionInvalid(string description)
    {
        if (string.IsNullOrWhiteSpace(description)) return true;
        
        return description.Length is < MinDescriptionLength or > MaxDescriptionLength;
    }
}