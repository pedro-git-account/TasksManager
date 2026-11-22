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
        
        Assert.Equal(description, task.Description);
        Assert.NotEqual(Guid.Empty, task.Id);
    }
    
    [Fact(DisplayName = "Descrição curta demais deve dar ArgumentException.")]
    public void ShortDescripton()
    {
        Assert.Throws<ArgumentException>(() => new TaskItem("abc", ValidCreatorId));
    }
    
    [Fact(DisplayName = "Descrição longa demais deve dar ArgumentException.")]
    public void LongDescripton()
    {
        Assert.Throws<ArgumentException>(() => new TaskItem(new string('a', 301), ValidCreatorId));
    }

    [Fact(DisplayName = "Ao atualizar uma descrição, o objeto deve ser atualizado e a função retornar Ok<TaskItem>.")]
    public void Description_Update()
    {
        var oldDescription = "estudar estruturas de dados";
        var newDescription = "estudar algoritmos";
        
        var task = new TaskItem(oldDescription, ValidCreatorId);

        var result = task.ChangeDescription(newDescription);

        Assert.IsType<Ok<TaskItem>>(result.Value);
        Assert.Equal(task.Description, newDescription);
    }

    [Fact(DisplayName = "Completar uma tarefa já completada deve retornar Conflict.")]
    public void Complete_Twice()
    {
        var task = new TaskItem("estudar Docker", ValidCreatorId);

        var result1 = task.Complete();
        
        Assert.IsType<Ok>(result1.Value);

        var result2 = task.Complete();
        
        Assert.IsType<Conflict>(result2.Value);
    }
}