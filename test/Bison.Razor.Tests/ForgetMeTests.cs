using Bison.Core.models;
using Bison.Infrastructure;
using Bison.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Bison.Razor.Tests;

public class ForgetMeTests : IDisposable
{
    private readonly InMemoryDb mem = new();
    private readonly AuthorRepository authorRepository;

    public ForgetMeTests()
    {
        authorRepository = new AuthorRepository(mem.Db);
    }

    public void Dispose() => mem.Dispose();

    private async Task<Author> CreateAuthor(string name)
    {
        var author = new Author { Name = name, Email = $"{name}@test.dk" };
        mem.Db.users.Add(author);
        await mem.Db.SaveChangesAsync();
        return author;
    }

    private async Task<ApplicationUser> CreateLogin(Author author)
    {
        var user = new ApplicationUser { UserName = author.Email, Email = author.Email, AuthorId = author.Id };
        mem.Db.Users.Add(user);
        await mem.Db.SaveChangesAsync();
        return user;
    }

    private async Task<Observation> CreateObservation(Author author, string text, string? photo = null)
    {
        var observation = new Observation { AuthorId = author.Id, Text = text, TimeStamp = DateTime.UtcNow, PhotoName = photo };
        mem.Db.readings.Add(observation);
        await mem.Db.SaveChangesAsync();
        return observation;
    }

    private async Task<Comment> CreateComment(Author author, Observation observation, string text)
    {
        var comment = new Comment { AuthorId = author.Id, ObservationId = observation.Id, Text = text, TimeStamp = DateTime.UtcNow };
        mem.Db.comments.Add(comment);
        await mem.Db.SaveChangesAsync();
        return comment;
    }

    [Fact]
    public async Task ForgetAuthorWithoutKeepingDeletesAuthorAndAllTheirPosts()
    {
        var alice = await CreateAuthor("alice");
        var bob = await CreateAuthor("bob");
        var login = await CreateLogin(alice);
        var aliceObservation = await CreateObservation(alice, "Alice's bird", "alice.jpg");
        var bobObservation = await CreateObservation(bob, "Bob's bird");
        await CreateComment(bob, aliceObservation, "Bob comments on Alice");
        await CreateComment(alice, bobObservation, "Alice comments on Bob");

        var photos = await authorRepository.ForgetAuthor(alice.Id, keepObservations: false);
        mem.Db.ChangeTracker.Clear();

        Assert.Equal(new[] { "alice.jpg" }, photos);
        Assert.False(await mem.Db.users.AnyAsync(a => a.Id == alice.Id));
        Assert.False(await mem.Db.readings.AnyAsync(o => o.Id == aliceObservation.Id));
        Assert.True(await mem.Db.readings.AnyAsync(o => o.Id == bobObservation.Id));
        Assert.Empty(await mem.Db.comments.ToListAsync());
        Assert.Null((await mem.Db.Users.SingleAsync(u => u.Id == login.Id)).AuthorId);
    }

    [Fact]
    public async Task ForgetAuthorKeepingObservationsMovesThemToDeletedUser()
    {
        var alice = await CreateAuthor("alice");
        var aliceObservation = await CreateObservation(alice, "Alice's bird", "alice.jpg");
        await CreateComment(alice, aliceObservation, "Alice comments on herself");

        var photos = await authorRepository.ForgetAuthor(alice.Id, keepObservations: true);
        mem.Db.ChangeTracker.Clear();

        Assert.Empty(photos);
        Assert.False(await mem.Db.users.AnyAsync(a => a.Id == alice.Id));
        var kept = await mem.Db.readings.Include(o => o.Author).SingleAsync(o => o.Id == aliceObservation.Id);
        Assert.Equal(Author.DeletedAuthorName, kept.Author.Name);
        Assert.Equal(string.Empty, kept.Author.Email);
        Assert.Empty(await mem.Db.comments.ToListAsync());
    }

    [Fact]
    public async Task ForgottenAuthorsShareOneDeletedUser()
    {
        var alice = await CreateAuthor("alice");
        var bob = await CreateAuthor("bob");
        await CreateObservation(alice, "Alice's bird");
        await CreateObservation(bob, "Bob's bird");

        await authorRepository.ForgetAuthor(alice.Id, keepObservations: true);
        await authorRepository.ForgetAuthor(bob.Id, keepObservations: true);
        mem.Db.ChangeTracker.Clear();

        Assert.Single(await mem.Db.users.ToListAsync());
        Assert.Equal(1, await mem.Db.readings.Select(o => o.AuthorId).Distinct().CountAsync());
    }
}