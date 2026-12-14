using System.Net;
using Tasks.Api.Features.Tasks;
using Tasks.Application.Types;
using Tasks.Domain;
using Xunit.Abstractions;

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

    internal static async Task<PageResult> JsonToPageResultExpectingNotNull(
        this HttpResponseMessage httpResponseMessage)
    {
        var pageResult = await httpResponseMessage.Content.ReadFromJsonAsync<PageResult>();

        Assert.NotNull(pageResult);
        Assert.NotNull(pageResult.TaskItems);

        return pageResult;
    }
    
    internal static async Task<TaskItemDto> GetTaskExpectingNotNull(this HttpClient client, Uri? location)
    {
        var dto = await client.GetFromJsonAsync<TaskItemDto>(location);

        Assert.NotNull(dto);
        Assert.NotNull(dto.Description);

        return dto;
    }

    internal static async Task CompleteTaskItemExpectingSuccess(this HttpClient client,
        Uri? location)
    {
        var completePath = $"{location?.ToString()}/complete";

        var updateTask = await client.PostAsync(completePath, null);
        
        Assert.Equal(HttpStatusCode.NoContent, updateTask.StatusCode);
    }
}

public class TasksControllerTest(ApiFactory factory, ITestOutputHelper output) : IClassFixture<ApiFactory>
{
    private const string OwnerId = "123";
    private const string ThiefId = "1234";

    private long GetRandomId => Random.Shared.NextInt64();
    
    private readonly string _validDescription = new('a', TaskItem.MinDescriptionLength);

    private async Task<HttpResponseMessage> CreateTaskExpectingSuccess(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest { Description = _validDescription });
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        return response;
    }
    
    [Fact(DisplayName = "Criar tarefa sem autenticação deve retornar 401, não testa auth de verdade, apenas se possui [Authorize].")]
    public async Task CreateWithoutAuth()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/tasks",
            new CreateTaskRequest { Description = _validDescription });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    [Fact(DisplayName = "Criar uma tarefa com descrição válida deve retornar 201 created, a localização e salvar.")]
    public async Task CreateTaskItem()
    {
        var client = factory.CreateClientAs($"{GetRandomId}");

        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest { Description = _validDescription });

        var getCreated = await client.GetAsync(response.Headers.Location);
        
        var body = await getCreated.Content.ReadAsStringAsync();

        output.WriteLine("Location: {0}\n Body: {1}", response.Headers.Location, body);
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        
        Assert.Equal(HttpStatusCode.OK, getCreated.StatusCode);
    }

    [Fact(DisplayName = "Criar e atualizar uma tarefa deve funcionar, retornar 200 OK e os dados atualizados para uma nova versão.")]
    public async Task UpdateOldDescription()
    {
        var owner = factory.CreateClientAs($"{GetRandomId}");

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
        var owner = factory.CreateClientAs($"{GetRandomId}");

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
        var owner = factory.CreateClientAs($"{GetRandomId}");

        var createTask = await CreateTaskExpectingSuccess(owner);

        await owner.CompleteTaskItemExpectingSuccess(createTask.Headers.Location);

        var getTask = await owner.GetAsync(createTask.Headers.Location);

        var task = await getTask.JsonToDtoExpectingNotNull();
        
        Assert.True(task.IsDone);
    }

    [Fact(DisplayName = "Completar uma tarefa já completada anteriormente deve retornar 204 no content SEM alterar a Version.")]
    public async Task CompleteTwice()
    {
        var owner = factory.CreateClientAs($"{GetRandomId}");

        var createTask = await CreateTaskExpectingSuccess(owner);

        var task = await createTask.JsonToDtoExpectingNotNull();

        var versionBeforeUpdate = task.Version;

        await owner.CompleteTaskItemExpectingSuccess(createTask.Headers.Location);
        
        var afterFirst = await owner.GetTaskExpectingNotNull(createTask.Headers.Location);

        await owner.CompleteTaskItemExpectingSuccess(createTask.Headers.Location);
        
        var afterSecond = await owner.GetTaskExpectingNotNull(createTask.Headers.Location);

        Assert.NotEqual(versionBeforeUpdate, afterFirst.Version);
        Assert.Equal(afterFirst.Version, afterSecond.Version);
    }

    [Fact(DisplayName = "Deletar uma tarefa deve retornar 204 no content e apagá-la.")]
    public async Task DeleteTaskItem()
    {
        var owner = factory.CreateClientAs($"{GetRandomId}");

        var createTask = await CreateTaskExpectingSuccess(owner);

        var deleteTask = await owner.DeleteAsync(createTask.Headers.Location);
        
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);

        var getTask = await owner.GetAsync(createTask.Headers.Location);
        
        Assert.Equal(HttpStatusCode.NotFound, getTask.StatusCode);
    }
    
    [Fact(DisplayName = "O delete é idempotente e deve retornar 204 no content mesmo em uma tarefa já deletada.")]
    public async Task DeleteTwice()
    {
        var owner = factory.CreateClientAs($"{GetRandomId}");

        var createTask = await CreateTaskExpectingSuccess(owner);

        await owner.DeleteAsync(createTask.Headers.Location);
        await owner.DeleteAsync(createTask.Headers.Location);
        await owner.DeleteAsync(createTask.Headers.Location);
        var deleteTask = await owner.DeleteAsync(createTask.Headers.Location);
        
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);
    }
    
    // testes de paginação EXIGEM PageSize = 2 para bom funcionamento (setado em ApiFactory.cs)
    
    [Fact(DisplayName = "Com 5 tarefas e 2 por página, avançar 3 páginas deve ter HasMore true (2) -> true (2) -> false (1), na mesma ordem de criação.")]
    public async Task Next3Pages()
    {
        var client = factory.CreateClientAs($"{GetRandomId}");

        var taskItemsIds = new Guid[5];

        for (var i = 0; i < 5; i++)
        {
            var createTask = await CreateTaskExpectingSuccess(client);

            var taskItem = await createTask.JsonToDtoExpectingNotNull();
        
            output.WriteLine("Tarefa número {0}: {1}\n", i + 1, taskItem);

            taskItemsIds[i] = taskItem.Id;
        }

        var firstPage = await client.GetAsync("/tasks/after");

        var pageResult = await firstPage.JsonToPageResultExpectingNotNull();
        
        Assert.True(pageResult.HasMore);
        Assert.Equal(2, pageResult.TaskItems.Count);
        Assert.Equal(taskItemsIds[..2], pageResult
            .TaskItems
            .Select(t => t.Id)
            .ToArray());

        var nextPage = await client.GetAsync($"/tasks/after?cursor={pageResult.NextCursor}");

        var page2Result = await nextPage.JsonToPageResultExpectingNotNull();

        Assert.True(page2Result.HasMore);
        Assert.Equal(2, page2Result.TaskItems.Count);
        Assert.Equal(taskItemsIds[2..4], page2Result
            .TaskItems
            .Select(t => t.Id)
            .ToArray());

        var lastPage = await client.GetAsync($"/tasks/after?cursor={page2Result.NextCursor}");

        var lastPageResult = await lastPage.JsonToPageResultExpectingNotNull();
        
        Assert.False(lastPageResult.HasMore);
        Assert.Single(lastPageResult.TaskItems);
        Assert.Equal(taskItemsIds[^1], lastPageResult.TaskItems[^1].Id);
    }
    
    [Fact(DisplayName = "Com 5 tarefas e 2 por página, voltar 3 páginas deve ter HasMore true (2) -> true (2) -> false (1), na mesma ordem de criação.")]
    public async Task Back3Pages()
    {
        var client = factory.CreateClientAs($"{GetRandomId}");

        var taskItemsIds = new Guid[5];

        for (var i = 0; i < 5; i++)
        {
            var createTask = await CreateTaskExpectingSuccess(client);

            var taskItem = await createTask.JsonToDtoExpectingNotNull();

            output.WriteLine("Tarefa número {0}: {1}\n", i + 1, taskItem);

            taskItemsIds[i] = taskItem.Id;
        }

        var lastPage = await client.GetAsync("/tasks/before");

        var lastPageResult = await lastPage.JsonToPageResultExpectingNotNull();

        Assert.True(lastPageResult.HasMore);
        Assert.Equal(2, lastPageResult.TaskItems.Count);
        Assert.Equal(taskItemsIds[^2..], lastPageResult
            .TaskItems
            .Select(t => t.Id)
            .ToArray());

        var previousPage = await client.GetAsync($"/tasks/before?cursor={lastPageResult.PreviousCursor}");

        var previousPageResult = await previousPage.JsonToPageResultExpectingNotNull();

        Assert.True(previousPageResult.HasMore);
        Assert.Equal(2, previousPageResult.TaskItems.Count);
        Assert.Equal(taskItemsIds[1..3], previousPageResult
            .TaskItems
            .Select(t => t.Id)
            .ToArray());

        var firstPage = await client.GetAsync($"/tasks/before?cursor={previousPageResult.PreviousCursor}");

        var firstPageResult = await firstPage.JsonToPageResultExpectingNotNull();

        Assert.False(firstPageResult.HasMore);
        Assert.Single(firstPageResult.TaskItems);
        Assert.Equal(taskItemsIds[0], firstPageResult.TaskItems[0].Id);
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

    [Fact(DisplayName = "Completar a tarefa de outro usuário não deve funcionar, não deve alterar nada e retornar 404, mesmo que o id esteja certo.")]
    public async Task CompleteOtherTaskItem()
    {
        var owner = factory.CreateClientAs(OwnerId);
        var thief = factory.CreateClientAs(ThiefId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        var task = await createTask.JsonToDtoExpectingNotNull();

        var completeTaskPath = $"{createTask.Headers.Location?.ToString()}/complete";
        var thiefComplete = await thief.PostAsync(completeTaskPath, null);

        var getUpdatedTask = await owner.GetAsync(createTask.Headers.Location);

        var updatedTask = await getUpdatedTask.JsonToDtoExpectingNotNull();
        
        Assert.Equal(HttpStatusCode.NotFound, thiefComplete.StatusCode);
        
        Assert.Equal(task.IsDone, updatedTask.IsDone);
    }
    
    // esses são feitos pelo Claude
    [Fact(DisplayName = "Atualizar a tarefa de outro usuário deve retornar 404 e não alterar nada.")]
    public async Task UpdateOtherTaskItem()
    {
        var owner = factory.CreateClientAs(OwnerId);
        var thief = factory.CreateClientAs(ThiefId);

        var createTask = await CreateTaskExpectingSuccess(owner);
        var task = await createTask.JsonToDtoExpectingNotNull();

        var thiefUpdate = await thief.PatchAsJsonAsync(createTask.Headers.Location,
            new UpdateTaskDescriptionRequest { Description = _validDescription + 'b', ExpectedVersion = task.Version });

        var after = await owner.GetTaskExpectingNotNull(createTask.Headers.Location);

        Assert.Equal(HttpStatusCode.NotFound, thiefUpdate.StatusCode);
        Assert.Equal(task.Description, after.Description);
    }

    [Fact(DisplayName = "Deletar a tarefa de outro usuário não deve apagá-la.")]
    public async Task DeleteOtherTaskItem()
    {
        var owner = factory.CreateClientAs(OwnerId);
        var thief = factory.CreateClientAs(ThiefId);

        var createTask = await CreateTaskExpectingSuccess(owner);

        await thief.DeleteAsync(createTask.Headers.Location);

        var ownerGet = await owner.GetAsync(createTask.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, ownerGet.StatusCode);
    }
}