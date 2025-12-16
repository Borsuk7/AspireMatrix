namespace AspireMatrix.Web.Clients;

public sealed class WebUserOptions
{
  public const string SectionName = "WebUser";

  public string UserName { get; set; } = "demo-user";

  public string Password { get; set; } = "Pass123$!";

  public string[] Roles { get; set; } = ["customer"];

  public int TokenCacheMinutes { get; set; } = 55;
}
