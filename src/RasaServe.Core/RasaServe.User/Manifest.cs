using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "RasaServe.User",
    Author = "The RasaServe Team",
    Website = "https://rasaServe.net",
    Version = "0.0.1",
    Description = "RasaServe.User",
    Category = "RasaServe.User"
)]

[assembly: Feature(
    Id = "RasaServe.User",
    Name = "RasaServe Users Registration",
    Description = "The registration feature allows external vendor users to sign up to the site and ask to confirm their email.",
    Category = "RasaServe",
    Dependencies = new[] { "OrchardCore.Users", "OrchardCore.Users.Registration", "OrchardCore.Email.Smtp" }
)]