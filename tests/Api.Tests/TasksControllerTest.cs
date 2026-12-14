using System.Net;
using Tasks.Api.Features.Tasks;
using Tasks.Application.Types;
using Tasks.Domain;

namespace Api.Tests;

file static class MapResponse
{
    internal static async Task<TaskItemDto> JsonToDtoExpectingNotNull(this HttpResponseMessage httpResponseMessage)
    {
        var taskItemDto = await httpResponseMessage.Content.ReadFromJsonAsync<TaskItemDto>();

        Assert.NotNull(taskItemDto);
        Assert.NotNull(taskItemDto.Description);

        return taskItemDto;
    }
    
    internal static async Task<TaskItemDto> GetTaskExpectingNotNull(this HttpClient client, Uri? location)
    {
        var dto = await client.GetFromJsonAsync<TaskItemDto>(location);

        Assert.NotNull(dto);
        Assert.NotNull(dto.Description);

        return dto;
    }

    internal static async Task<HttpResponseMessage> CompleteTaskItemExpectingSuccess(this HttpClient client,
        Uri? location)
    {
        var completePath = $"{location?.ToString()}/complete";

        var updateTask = await client.PostAsync(completePath, null);
        
        Assert.Equal(HttpStatusCode.NoContent, updateTask.StatusCode);

        return updateTask;
    }
}

public class TasksControllerTest(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string OwnerId = "123";
    private const string ThiefId = "1234";
    
    private readonly string _validDescription = new('a', TaskItem.MinDescriptionLength);

    private async Task<HttpResponseMessage> CreateTaskExpectingSuccess(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest { Description = _validDescription });
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        return response;
    }
    
    [Fact(DisplayName = "Criar uma tarefa com descrição válida deve retornar 201 created, a localização e salvar.")]
    public async Task CreateTaskItem()
    {
        var client = factory.CreateClientAs("12345");

        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest { Description = _validDescription });
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var getCreated = await client.GetAsync(response.Headers.Location);
        
        Assert.Equal(HttpStatusCode.OK, getCreated.StatusCode);
    }

    [Fact(DisplayName = "Buscar a tarefa de outro usuário deve retornar 404 not found mesmo que o id esteja certo.")]
    public async Task GetOtherTaskItem()
    {
        var owner = factory.CreateClientAs(OwnerId);
        var thief = factory.CreateClientAs(ThiefId);

        var response = await CreateTaskExpectingSuccess(owner);

        var ownerGet = await owner.GetAsync(response.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, ownerGet.StatusCode);

        var thiefGet = await thief.GetAsync(response.Headers.Location);
        
        Assert.Equal(HttpStatusCode.NotFound, thiefGet.StatusCode);
    }

    [Fact(DisplayName = "Criar e atualizar uma tarefa deve funcionar, retornar 200 OK e os dados atualizados para uma nova versão.")]
    public async Task UpdateOldDescription()
    {
        var owner = factory.CreateClientAs(OwnerId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        var firstVersion = (await createTask.JsonToDtoExpectingNotNull()).Version;

        var newDescription = _validDescription + 'b';
        
        var updateTask = await owner.PatchAsJsonAsync(createTask.Headers.Location, new UpdateTaskDescriptionRequest { Description = newDescription, ExpectedVersion = firstVersion});
        
        var task = await updateTask.JsonToDtoExpectingNotNull();
        
        Assert.Equal(HttpStatusCode.OK, updateTask.StatusCode);
        
        Assert.Equal(newDescription, task.Description);
        Assert.NotEqual(firstVersion, task.Version);
    }

    [Fact(DisplayName = "Atualizar uma tarefa na versão antiga deve retornar 409 Conflict.")]
    public async Task UpdateWithConflict()
    {
        var owner = factory.CreateClientAs(OwnerId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        var firstVersion = (await createTask.JsonToDtoExpectingNotNull()).Version;

        var newDescription = _validDescription + 'b';
        
        await owner.PatchAsJsonAsync(createTask.Headers.Location, new UpdateTaskDescriptionRequest { Description = newDescription, ExpectedVersion = firstVersion });

        var oldUpdate = await owner.PatchAsJsonAsync(createTask.Headers.Location, new UpdateTaskDescriptionRequest { Description = _validDescription, ExpectedVersion = firstVersion});
        
        Assert.Equal(HttpStatusCode.Conflict, oldUpdate.StatusCode);
    }

    [Fact(DisplayName = "Completar uma tarefa deve retornar 204 no content.")]
    public async Task CompleteTaskItem()
    {
        var owner = factory.CreateClientAs(OwnerId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        var updateTask = await owner.CompleteTaskItemExpectingSuccess(createTask.Headers.Location);
        
        Assert.Equal(HttpStatusCode.NoContent, updateTask.StatusCode);
    }

    [Fact(DisplayName = "Completar uma tarefa já completada anteriormente deve retornar 204 no content SEM alterar a RowVersion.")]
    public async Task CompleteTwice()
    {
        var owner = factory.CreateClientAs(OwnerId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        var task = await createTask.JsonToDtoExpectingNotNull();

        var versionBeforeUpdate = task.Version;

        var updateTask = await owner.CompleteTaskItemExpectingSuccess(createTask.Headers.Location);
        var afterFirst = await owner.GetTaskExpectingNotNull(createTask.Headers.Location);

        var secondUpdateTask = await owner.CompleteTaskItemExpectingSuccess(createTask.Headers.Location);
        var afterSecond = await owner.GetTaskExpectingNotNull(createTask.Headers.Location);

        Assert.Equal(HttpStatusCode.NoContent, updateTask.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondUpdateTask.StatusCode);

        Assert.NotEqual(versionBeforeUpdate, afterFirst.Version);
        Assert.Equal(afterFirst.Version, afterSecond.Version);
    }

    [Fact(DisplayName = "Deletar uma tarefa deve retornar 204 no content.")]
    public async Task DeleteTaskItem()
    {
        var owner = factory.CreateClientAs(OwnerId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        var deleteTask = await owner.DeleteAsync(createTask.Headers.Location);
        
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);
    }
    
    [Fact(DisplayName = "O delete é idempotente e deve retornar 204 no content mesmo em uma tarefa já deletada.")]
    public async Task DeleteTwice()
    {
        var owner = factory.CreateClientAs(OwnerId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        await owner.DeleteAsync(createTask.Headers.Location);
        await owner.DeleteAsync(createTask.Headers.Location);
        await owner.DeleteAsync(createTask.Headers.Location);
        var deleteTask = await owner.DeleteAsync(createTask.Headers.Location);
        
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);
    }
}