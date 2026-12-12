using BlaBlaDinner.Api;
using BlaBlaDinner.Application;
using BlaBlaDinner.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
{
    builder.Services
        .AddPresentation()
        .AddApplication()
        .AddInfrastructure(builder.Configuration);


}
var app = builder.Build();
{
    // errorhandling through middleware.
    // app.UseMiddleware<ErrorHandlingMiddleware>();


    app.UseExceptionHandler("/Error");
    app.UseHttpsRedirection();

    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.Run();
}
