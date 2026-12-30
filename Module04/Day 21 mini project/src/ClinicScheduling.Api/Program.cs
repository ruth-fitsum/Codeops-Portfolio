var builder = WebApplication.CreateBuilder(args);

// Empty scaffold ready for Build I tomorrow.
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthorization();
app.Run();
