using DesktopPet.Core.Configuration;
using Xunit;

namespace DesktopPet.Core.Tests;

public class JsonConfigurationTests : IDisposable
{
    private readonly string _testConfigPath;

    public JsonConfigurationTests()
    {
        _testConfigPath = Path.GetTempFileName();
    }

    [Fact]
    public void Get_ExistingKey_ShouldReturnValue()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, """{"TestKey": "TestValue"}""");
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        var result = config.Get<string>("TestKey");

        // Assert
        Assert.Equal("TestValue", result);
    }

    [Fact]
    public void Get_NonExistingKey_ShouldReturnDefault()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, "{}");
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        var result = config.Get<string>("NonExisting");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void Get_WithDefaultValue_ShouldReturnDefaultWhenNotFound()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, "{}");
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        var result = config.Get("NonExisting", "DefaultValue");

        // Assert
        Assert.Equal("DefaultValue", result);
    }

    [Fact]
    public void Set_AndGet_ShouldPersistValue()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, "{}");
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        config.Set("NewKey", "NewValue");
        var result = config.Get<string>("NewKey");

        // Assert
        Assert.Equal("NewValue", result);
    }

    [Fact]
    public void Save_ShouldWriteToFile()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, "{}");
        var config = new JsonConfiguration(_testConfigPath);
        config.Set("SavedKey", "SavedValue");

        // Act
        config.Save();

        // Assert
        var content = File.ReadAllText(_testConfigPath);
        Assert.Contains("SavedKey", content);
        Assert.Contains("SavedValue", content);
    }

    [Fact]
    public void Load_ShouldReadFromFile()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, """{"LoadedKey": "LoadedValue"}""");

        // Act
        var config = new JsonConfiguration(_testConfigPath);
        var result = config.Get<string>("LoadedKey");

        // Assert
        Assert.Equal("LoadedValue", result);
    }

    [Fact]
    public void Get_ComplexObject_ShouldDeserialize()
    {
        // Arrange
        var json = """
        {
            "Settings": {
                "Name": "Test",
                "Value": 42
            }
        }
        """;
        File.WriteAllText(_testConfigPath, json);
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        var result = config.Get<TestSettings>("Settings");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test", result.Name);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Set_ExistingKey_ShouldUpdateValue()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, """{"Key": "OldValue"}""");
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        config.Set("Key", "NewValue");
        var result = config.Get<string>("Key");

        // Assert
        Assert.Equal("NewValue", result);
    }

    [Fact]
    public void Get_IntValue_ShouldReturnCorrectType()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, """{"Count": 42}""");
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        var result = config.Get<int>("Count");

        // Assert
        Assert.Equal(42, result);
    }

    [Fact]
    public void Get_BoolValue_ShouldReturnCorrectType()
    {
        // Arrange
        File.WriteAllText(_testConfigPath, """{"Enabled": true}""");
        var config = new JsonConfiguration(_testConfigPath);

        // Act
        var result = config.Get<bool>("Enabled");

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Constructor_FileNotExists_ShouldCreateEmptyConfig()
    {
        // Arrange
        var nonExistingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        // Act & Assert
        var exception = Record.Exception(() => new JsonConfiguration(nonExistingPath));
        Assert.Null(exception);
    }

    public void Dispose()
    {
        if (File.Exists(_testConfigPath))
        {
            File.Delete(_testConfigPath);
        }
    }

    private class TestSettings
    {
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }
}
