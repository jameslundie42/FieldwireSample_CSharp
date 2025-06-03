using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static FieldwireSample_CSharp.lib.TokenManager;
using static FieldwireSample_CSharp.lib.SuperClient;
using static FieldwireSample_CSharp.lib.RegionalClient;

namespace FieldwireSample_CSharp.lib
{
  internal static class SampleCalls
  {
    // Update the Execute method to pass the 'region' argument to ExecuteSampleSuperCalls.
    public static void Execute(
        string refreshToken,
        string accessToken,
        string region,
        string emailForProjectInvite,
        string localFilePathForPlan)
    {
      TokenManager tokenManager = new(
          refreshToken: refreshToken,
          accessToken: accessToken
      );

      ExecuteSampleSuperCalls(tokenManager, region); // Pass 'region' here.

      ExecuteSampleRegionalCalls(
          tokenManager,
          region,
          emailForProjectInvite,
          localFilePathForPlan
      );
    }

    // Fix for CS7036: Add the missing 'region' parameter when creating a SuperClient instance.
    // The 'region' parameter is already available in the Execute method's arguments.

    private static void ExecuteSampleSuperCalls(TokenManager tokenManager, string region)
    {
      SuperClient superClient = new(tokenManager, region); // Pass the 'region' argument here.
      var usersTask = superClient.GetAsync(url: "account/users");
      var users = usersTask.Result; // Ensure the task is awaited or resolved

      var usersInfo = users
          .EnumerateArray() // Assuming users is a JsonElement, use EnumerateArray to iterate
          .Select(u => $"{u.GetProperty("user").GetProperty("account_role")}: {u.GetProperty("user").GetProperty("email")}")
          .OrderBy(info => info)
          .Aggregate((current, next) => current + "\n" + next);

      LogInfo(purpose: "Users in account", data: usersInfo);
    }

    // Regional endpoints are used for projects, templates etc.
    private static void ExecuteSampleRegionalCalls(
    TokenManager tokenManager,
    string region,
    string emailForProjectInvite,
    string localFilePathForPlan)
    {
      var regionalClient = new RegionalClient(
          tokenManager: tokenManager,
          region: region
      );

      // List projects
      var projectsTask = regionalClient.GetAsync(url: "projects");
      var projects = projectsTask.Result; // Ensure the task is awaited or resolved
      var projectsInfo = projects
          .EnumerateArray() // Assuming projects is a JsonElement, use EnumerateArray to iterate
          .Select(p => $"{p.GetProperty("id")}: {p.GetProperty("name")}")
          .OrderBy(info => info)
          .Aggregate((current, next) => current + "\n" + next);

      LogInfo("Projects in account", projectsInfo);

      // Create a new project
      var projectTask = regionalClient.PostAsync(
          url: "projects",
          body: new Dictionary<string, object> { { "name", "New project" } }
      );
      var project = projectTask.Result; // Ensure the task is awaited or resolved

      LogInfo("Created project", project);

      // Invite a user to a project
      var responseTask = regionalClient.PostAsync(
          url: $"projects/{project.GetProperty("id")}/users/invite",
          body: new Dictionary<string, object> { { "email", emailForProjectInvite } }
      );
      var response = responseTask.Result; // Ensure the task is awaited or resolved

      var user = response.GetProperty("users").EnumerateArray().First(); // Use EnumerateArray for JsonElement
      LogInfo("Invited user to project", user);

      // Add a task to a project
      var taskTask = regionalClient.PostAsync(
          url: $"projects/{project.GetProperty("id")}/tasks",
          body: new Dictionary<string, object>
          {
                { "name", "Todo" },
                { "priority", 1 },
                { "owner_user_id", user.GetProperty("id") },
                { "creator_user_id", user.GetProperty("id") },
                { "last_editor_user_id", user.GetProperty("id") }
          }
      );
      var task = taskTask.Result; // Ensure the task is awaited or resolved

      LogInfo("Created task", task);

      // Update a task
      var updatedTask = regionalClient.PatchAsync(
          url: $"projects/{project.GetProperty("id")}/tasks/{task.GetProperty("id")}",
          body: new Dictionary<string, object>
          {
                { "priority", 2 },
                { "due_at", DateTime.Now },
                { "last_editor_user_id", user.GetProperty("id") }
          }
      );

      LogInfo("Updated task", updatedTask);

      // Upload a plan to a project. Multiple steps:
      //   - upload a plan to Fieldwire's S3 bucket
      //   - inform Fieldwire about the upload plan
      var fileUrl = regionalClient.UploadFileAsync(
          localFilePath: localFilePathForPlan
      );

      var sheetUpload = regionalClient.PostAsync(
          url: $"projects/{project.GetProperty("id")}/sheet_uploads",
          body: new Dictionary<string, object>
          {
                { "name", Path.GetFileName(localFilePathForPlan) },
                { "file_url", fileUrl },
                { "file_size", new FileInfo(localFilePathForPlan).Length },
                { "user_id", user.GetProperty("id") }
          }
      );

      LogInfo("Plan uploaded for processing", sheetUpload);
    }

    private static void LogInfo(string purpose, object data)
    {
      Console.WriteLine("===============================================");
      Console.WriteLine(purpose);
      Console.WriteLine(data);
      Console.WriteLine("===============================================\n");
    }
  }
}
