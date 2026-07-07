using CasesApi;
using Microsoft.EntityFrameworkCore;
using Receipt.AspNetCore;
using Receipt.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<CasesDbContext>(options =>
    options.UseSqlite("DataSource=receipts.db")
);

builder.Services.AddEntityFrameworkReceipt<CasesDbContext>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CasesDbContext>();
    db.Database.OpenConnection();
    db.Database.EnsureCreated();
}

app.MapPost(
        "/cases",
        async Task<IResult> (CreateCaseRequest request, CasesDbContext db, IConfiguration config) =>
        {
            var testDelay = config.GetValue<int>("TestDelay");
            if (testDelay > 0)
            {
                await Task.Delay(testDelay);
            }

            if (request.Title == "__throw__")
            {
                throw new InvalidOperationException("Simulated server error");
            }

            if (request.Title == "__bad_request__")
            {
                return Results.BadRequest(new { code = "case.bad_request" });
            }

            var entity = new Case
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                Description = request.Description,
                CreatedAt = DateTimeOffset.UtcNow,
            };

            db.Cases.Add(entity);

            var dto = new CaseDto(entity.Id, entity.Title, entity.Description, entity.CreatedAt);
            return TypedResults.Created($"/cases/{entity.Id}", dto);
        }
    )
    .WithReceipt<CreateCaseRequest>(x =>
        x.Operation("CreateCase")
            .KeyFromHeader("Idempotency-Key")
            .ScopedBy(ctx => "")
            .Fingerprint(req => new { req.Title, req.Description })
            .ReplayCreatedResource<Case>()
            .UseSameTransactionAs<CasesDbContext>()
            .ExpiresAfter(TimeSpan.FromHours(24))
    );

app.Run();
