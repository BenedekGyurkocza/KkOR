using System;
using System.Text.Json;
using KkOR.Data;
using Xunit;

namespace Tests
{
    public class DataLoaderTests
    {
        private readonly DataLoader _loader = new();

        private static string CreateJson(
            object? categories = null,
            object? books = null,
            object? members = null,
            object? clubs = null,
            object? events = null,
            object? registrations = null,
            object? reviews = null)
        {
            return JsonSerializer.Serialize(new
            {
                Categories = categories ?? Array.Empty<object>(),
                Books = books ?? Array.Empty<object>(),
                Members = members ?? Array.Empty<object>(),
                Clubs = clubs ?? Array.Empty<object>(),
                Events = events ?? Array.Empty<object>(),
                Registrations = registrations ?? Array.Empty<object>(),
                Reviews = reviews ?? Array.Empty<object>()
            });
        }

        [Fact]
        public void LoadFrom_EmptyCollections_ReturnsEmptyStorage()
        {
            var result = _loader.LoadFrom(CreateJson());

            Assert.NotNull(result);
            Assert.Empty(result.Categories);
            Assert.Empty(result.Books);
            Assert.Empty(result.Members);
        }

        [Fact]
        public void LoadFrom_NullCategoryList_ThrowsException()
        {
            string json = """
            {
                "Categories": null,
                "Books": [],
                "Members": [],
                "Clubs": [],
                "Events": [],
                "Registrations": [],
                "Reviews": []
            }
            """;

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(json));
        }

        [Fact]
        public void LoadFrom_NullCategoryElement_ThrowsException()
        {
            string json = CreateJson(
                categories: new object?[] { null });

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(json));
        }

        [Fact]
        public void LoadFrom_DuplicateCategoryIds_ThrowsException()
        {
            var categories = new[]
            {
                new { CategoryId = "CAT01", Name = "Sci-Fi", Active = true },
                new { CategoryId = "CAT01", Name = "Fantasy", Active = true }
            };

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(CreateJson(categories: categories)));
        }

        [Fact]
        public void LoadFrom_EmptyCategoryName_ThrowsException()
        {
            var categories = new[]
            {
                new { CategoryId = "CAT01", Name = "", Active = true }
            };

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(CreateJson(categories: categories)));
        }

        [Fact]
        public void LoadFrom_BookWithEmptyTitle_ThrowsException()
        {
            var categories = new[]
            {
                new { CategoryId = "CAT01", Name = "Sci-Fi", Active = true }
            };

            var books = new[]
            {
                new
                {
                    BookId = "B001",
                    Title = "",
                    Author = "Frank Herbert",
                    Isbn = "123456789",
                    PublishedYear = 1965,
                    CategoryId = "CAT01",
                    Active = true
                }
            };

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(CreateJson(
                    categories: categories,
                    books: books)));
        }

        [Fact]
        public void LoadFrom_BookWithUnknownCategory_ThrowsException()
        {
            var books = new[]
            {
                new
                {
                    BookId = "B001",
                    Title = "Dűne",
                    Author = "Frank Herbert",
                    Isbn = "123456789",
                    PublishedYear = 1965,
                    CategoryId = "UNKNOWN",
                    Active = true
                }
            };

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(CreateJson(books: books)));
        }

        [Fact]
        public void LoadFrom_UnknownMemberRole_ThrowsException()
        {
            var members = new[]
            {
                new
                {
                    MemberId = "M001",
                    Name = "Teszt Tag",
                    Email = "test@test.hu",
                    Role = "unknown"
                }
            };

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(CreateJson(members: members)));
        }

        [Fact]
        public void LoadFrom_DuplicateMemberIds_ThrowsException()
        {
            var members = new[]
            {
                new
                {
                    MemberId = "M001",
                    Name = "Első Tag",
                    Email = "first@test.hu",
                    Role = "member"
                },
                new
                {
                    MemberId = "M001",
                    Name = "Második Tag",
                    Email = "second@test.hu",
                    Role = "member"
                }
            };

            Assert.Throws<InvalidOperationException>(
                () => _loader.LoadFrom(CreateJson(members: members)));
        }

        [Fact]
        public void LoadFrom_MalformedJson_ThrowsJsonException()
        {
            const string json = "{ invalid json }";

            Assert.Throws<JsonException>(
                () => _loader.LoadFrom(json));
        }
    }
}