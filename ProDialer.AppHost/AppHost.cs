using Azure.Provisioning.Storage;
using Projects;

var builder = DistributedApplication.CreateBuilder(args);

var dbServer = builder.AddAzureSqlServer("sql-prodialer") 
//  .AddDatabase("ProDialer")
    .RunAsContainer();

var db = dbServer.AddDatabase("db-prodialer");

var openAIName = builder.AddParameter(name: "openAIName", value: "OAI-Bezalu-NCUS");
var openAIResourceGroup = builder.AddParameter(name: "openAIResourceGroup", value: "RG-Cognitive-prod");
var openAi = builder.AddAzureOpenAI("openai")
    .AsExisting(openAIName, openAIResourceGroup);
openAi.AddDeployment(
    name: "prodialer-whisper",
    modelName: "whisper",
    modelVersion: "001"
);

//var storage = builder.AddAzureStorage("sta-prodialer")
//    .RunAsEmulator(azurite =>
//     {
//            azurite.WithBlobPort(10000)
//                .WithQueuePort(10001)
//                .WithTablePort(10002);
//     });

builder.AddAzureFunctionsProject<ProDialer_Functions>("func-prodialer")
    //.WithHostStorage(storage)
    //.WithRoleAssignments(storage, StorageBuiltInRole.StorageBlobDataOwner)
    .WithReference(db)
    .WaitFor(db);

builder.Build().Run();
