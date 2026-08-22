using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "RasaServe Provisioning",
    Author = "The RasaServe Team",
    Website = "https://rasaserve.net",
    Version = "0.0.1",
    Description = "Creates and tears down tenants: demo previews and real restaurant signups.",
    Category = "Platform",
    Dependencies = ["OrchardCore.Tenants"]
)]
