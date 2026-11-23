using Tasks.Domain.Common.Result;

namespace Tasks.Domain.Tests;

public class TaskItemTest
{
    private const ulong ValidCreatorId = 1;

    [Fact(DisplayName = "Criar uma tarefa com dados válidos deve funcionar e o Guid deve ser diferente de Empty.")]
    public void CreateTask()
    {
        var description = "estudar programação funcional";
            
        var task = new TaskItem(description, ValidCreatorId);
        
        Assert.Equal(task.Description, description);
        Assert.NotEqual(Guid.Empty, task.Id);
    }
    
    [Fact(DisplayName = "Descrição curta demais deve dar ArgumentException.")]
    public void ShortDescription()
    {
        Assert.Throws<ArgumentException>(() => new TaskItem(new string('a', TaskItem.MinDescriptionLength - 1), ValidCreatorId));
    }
    
    [Fact(DisplayName = "Descrição longa demais deve dar ArgumentException.")]
    public void LongDescription()
    {
        Assert.Throws<ArgumentException>(() => new TaskItem(new string('a', TaskItem.MaxDescriptionLength + 1), ValidCreatorId));
    }

    [Theory(DisplayName = "Descrição exatamente no limite deve ser aceita.")]
    [InlineData(TaskItem.MinDescriptionLength)]
    [InlineData(TaskItem.MaxDescriptionLength)]
    public void OnLimitDescription(int length)
    {
        var exception = Record.Exception(() => new TaskItem(new string('a', length), ValidCreatorId));

        Assert.Null(exception);
    }

    [Fact(DisplayName = "Ao atualizar uma descrição, o objeto deve ser atualizado e a função retornar Unit.")]
    public void Description_Update()
    {
        var oldDescription = "estudar estruturas de dados";
        var newDescription = "estudar algoritmos";
        
        var task = new TaskItem(oldDescription, ValidCreatorId);

        var result = task.ChangeDescription(newDescription);

        Assert.IsType<Unit>(result.Value);
        Assert.Equal(task.Description, newDescription);
    }

    [Fact(DisplayName = "A descrição não deve ser atualizada se for inválida")]
    public void Description_InvalidUpdate()
    {
        var description = "descrição válida";
        
        var task = new TaskItem(description, ValidCreatorId);

        var changeResult = task.ChangeDescription(new string(' ', TaskItem.MaxDescriptionLength + 1));
        
        Assert.IsType<InvalidData>(changeResult.Value);
        Assert.Equal(description, task.Description);
    }

    [Fact(DisplayName = "Completar uma tarefa deve ser idempotente.")]
    public void Complete_Twice()
    {
        var task = new TaskItem("estudar Docker", ValidCreatorId);

        var result1 = task.Complete();

        Assert.True(task.IsDone);
        Assert.IsType<Unit>(result1);

        var result2 = task.Complete();
        
        Assert.IsType<Unit>(result2);
        Assert.True(task.IsDone);
    }
}