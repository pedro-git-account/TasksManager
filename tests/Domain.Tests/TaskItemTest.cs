using Tasks.Domain;
using Tasks.Domain.Common.Results;

namespace Domain.Tests;

public class TaskItemTest
{
    private const ulong ValidCreatorId = 1;

    private static TaskItem CreateValidTask(string description) =>
        Assert.IsType<TaskItem>(TaskItem.Create(description, ValidCreatorId).Value);

    [Fact(DisplayName = "Criar uma tarefa com dados válidos deve funcionar e o Guid deve ser diferente de Empty.")]
    public void CreateTask()
    {
        var description = "estudar programação funcional";
            
        var task = CreateValidTask(description);
        
        Assert.Equal(description, task.Description);
        Assert.NotEqual(Guid.Empty, task.Id);
    }
    
    [Fact(DisplayName = "Descrição curta demais deve retornar InvalidData.")]
    public void ShortDescription()
    {
        var result = TaskItem.Create(new string('a', TaskItem.MinDescriptionLength - 1), ValidCreatorId);

        Assert.IsType<InvalidData>(result.Value);
    }
    
    [Fact(DisplayName = "Descrição longa demais deve retornar InvalidData.")]
    public void LongDescription()
    {
        var result = TaskItem.Create(new string('a', TaskItem.MaxDescriptionLength + 1), ValidCreatorId);

        Assert.IsType<InvalidData>(result.Value);
    }

    [Theory(DisplayName = "Descrição exatamente no limite deve ser aceita.")]
    [InlineData(TaskItem.MinDescriptionLength)]
    [InlineData(TaskItem.MaxDescriptionLength)]
    public void OnLimitDescription(int length)
    {
        var result = TaskItem.Create(new string('a', length), ValidCreatorId);

        Assert.IsType<TaskItem>(result.Value);
    }

    [Fact(DisplayName = "Ao atualizar uma descrição, o objeto deve ser atualizado e a função retornar Unit.")]
    public void Description_Update()
    {
        var oldDescription = "estudar estruturas de dados";
        var newDescription = "estudar algoritmos";
        
        var task = CreateValidTask(oldDescription);

        var result = task.ChangeDescription(newDescription);

        Assert.IsType<Unit>(result.Value);
        Assert.Equal(newDescription, task.Description);
    }

    [Fact(DisplayName = "A descrição não deve ser atualizada se for inválida")]
    public void Description_InvalidUpdate()
    {
        var description = "descrição válida";
        
        var task = CreateValidTask(description);

        var changeResult = task.ChangeDescription(new string('a', TaskItem.MaxDescriptionLength + 1));
        
        Assert.IsType<InvalidData>(changeResult.Value);
        Assert.Equal(description, task.Description);
    }

    [Fact(DisplayName = "Descrição vazia não deve ser válida.")]
    public void Description_Empty()
    {
        var createResult = TaskItem.Create(new string(' ', TaskItem.MinDescriptionLength), ValidCreatorId);

        Assert.IsType<InvalidData>(createResult.Value);
    }

    [Fact(DisplayName = "Atualização com espaços vazios deve ser recusada e o conteúdo igual")]
    public void Description_Empty_Update()
    {
        var task = CreateValidTask("estudar SQL e JWT");

        var expectedDescription = task.Description;

        var changeResult = task.ChangeDescription("abc  ");

        Assert.IsType<InvalidData>(changeResult.Value);
        Assert.Equal(expectedDescription, task.Description);
    }
}