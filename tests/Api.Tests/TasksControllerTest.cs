using System.Net;
using Tasks.Domain;

namespace Api.Tests;

public class TasksControllerTest(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly string _validDescription = new('a', TaskItem.MinDescriptionLength);
    
    [Fact(DisplayName = "Criar uma tarefa com descrição válida deve retornar 201.")]
    public async Task CreateTaskItem()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/tasks", new
        {
            Description = _validDescription
        });
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}