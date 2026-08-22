using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "RasaServe Provisioning",
    Author = "The RasaServe Team",
    Website = "https://rasaserve.net",
    Version = "0.0.1",
    Description = "Demo tenant lockdown, platform support sessions, and tenant provisioning.",
    Category = "Platform",

    // Users, for the Identity cookie a support session signs into. Deliberately NOT
    // OrchardCore.Tenants: this module runs on demo and restaurant tenants too, and they
    // must never get the tenants management UI.
    Dependencies = ["OrchardCore.Users"]
)]
