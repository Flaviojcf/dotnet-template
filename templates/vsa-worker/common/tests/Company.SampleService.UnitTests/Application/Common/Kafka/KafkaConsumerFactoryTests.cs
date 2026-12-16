using Company.SampleService.Application.Common.Kafka;
using Company.SampleService.Application.Common.Settings;
using Confluent.Kafka;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Company.SampleService.UnitTests.Application.Common.Kafka;

public sealed class KafkaConsumerFactoryTests
{
    [Fact]
    public void Given_SettingsWithoutCredentials_When_CreateConfig_Then_UsesManualCommitWithoutSasl()
    {
        // Arrange
        var settings = new KafkaSettings { BootstrapServers = "localhost:9092", GroupId = "group" };

        // Act
        var config = KafkaConsumerFactory.CreateConfig(settings);

        // Assert
        config.BootstrapServers.Should().Be("localhost:9092");

        config.GroupId.Should().Be("group");

        config.EnableAutoCommit.Should().BeFalse();

        config.SaslUsername.Should().BeNull();
    }

    [Fact]
    public void Given_SettingsWithCredentials_When_CreateConfig_Then_ConfiguresSasl()
    {
        // Arrange
        var settings = new KafkaSettings
        {
            BootstrapServers = "kafka:9093",
            GroupId = "group",
            SecurityProtocol = SecurityProtocol.SaslSsl,
            SaslUsername = "user",
            SaslPassword = "password"
        };

        // Act
        var config = KafkaConsumerFactory.CreateConfig(settings);

        // Assert
        config.SecurityProtocol.Should().Be(SecurityProtocol.SaslSsl);

        config.SaslMechanism.Should().Be(SaslMechanism.ScramSha512);

        config.SaslUsername.Should().Be("user");

        config.SaslPassword.Should().Be("password");
    }

    [Fact]
    public void Given_ValidSettings_When_Create_Then_BuildsAConsumer()
    {
        // Arrange
        var settings = Options.Create(new KafkaSettings { BootstrapServers = "localhost:9092", GroupId = "group" });

        var factory = new KafkaConsumerFactory(settings, NullLogger<KafkaConsumerFactory>.Instance);

        // Act
        using var consumer = factory.Create();

        // Assert
        consumer.Should().NotBeNull();
    }
}
