using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NftApi.Controllers;
using NftApi.Core.Data;
using NftApi.Core.Models;
using NftApi.Core.Services;
using NftApi.Services;
using System.Text;

namespace NftApi.Tests.Integration;

public class FileUploadIntegrationTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly FileProcessingService _fileProcessingService;
    private readonly UploadController _uploadController;
    private readonly Mock<ILogger<FileProcessingService>> _fileServiceLoggerMock;
    private readonly Mock<ILogger<UploadController>> _controllerLoggerMock;
    private readonly Mock<IApiKeyService> _apiKeyServiceMock;

    public FileUploadIntegrationTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _fileServiceLoggerMock = new Mock<ILogger<FileProcessingService>>();
        _controllerLoggerMock = new Mock<ILogger<UploadController>>();
        _apiKeyServiceMock = new Mock<IApiKeyService>();

        _fileProcessingService = new FileProcessingService(_context, _fileServiceLoggerMock.Object);
        _uploadController = new UploadController(_fileProcessingService, _controllerLoggerMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    private void SetValidApiKey()
    {
        _uploadController.ControllerContext.HttpContext.Request.Headers["X-API-Key"] = "test-integration-key";
        _apiKeyServiceMock.Setup(x => x.IsValidApiKey("test-integration-key")).Returns(true);
    }

    private IFormFile CreateMockFormFile(string content, string fileName = "test.csv")
    {
        var fileMock = new Mock<IFormFile>();
        var ms = new MemoryStream(Encoding.UTF8.GetBytes(content));

        fileMock.Setup(_ => _.OpenReadStream()).Returns(ms);
        fileMock.Setup(_ => _.FileName).Returns(fileName);
        fileMock.Setup(_ => _.Length).Returns(ms.Length);
        fileMock.Setup(_ => _.ContentType).Returns("text/csv");

        return fileMock.Object;
    }

    [Fact]
    public async Task UploadPeopleFile_Integration_WithValidApiKey_ProcessesSuccessfully()
    {
        // Arrange
        SetValidApiKey();
        var csvContent = "FirstName,Surname,Dob,Address,Postcode\nJohn,Smith,23/09/1980,15 Station Road,CB3 5RR";
        var file = CreateMockFormFile(csvContent);

        // Act
        var result = await _uploadController.UploadPeopleFile(file);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        dynamic response = okResult.Value;
        Assert.Equal(1, response.SuccessfulRecords);
        Assert.Equal(0, response.FailedRecords);

        // Verify data was actually saved to database
        Assert.Single(await _context.People.ToListAsync());
        var savedPerson = await _context.People.FirstAsync();
        Assert.Equal("John", savedPerson.FirstName);
        Assert.Equal("Smith", savedPerson.Surname);
    }

    [Fact]
    public async Task UploadFinancialRecordsFile_Integration_WithValidApiKey_ProcessesSuccessfully()
    {
        // Arrange
        SetValidApiKey();

        // Add person first
        var person = new Person
        {
            FirstName = "John",
            Surname = "Smith",
            DateOfBirth = new DateTime(1980, 9, 23),
            Postcode = "CB3 5RR"
        };
        await _context.People.AddAsync(person);
        await _context.SaveChangesAsync();

        var csvContent = "FirstName,Surname,Dob,Postcode,AccountType,InitialAmount,TotalPaymentAmount,RepaymentAmount,RemainingAmount,TransactionDate,MinimumPaymentAmount,InterestRate,InitialTerm,RemainingTerm,Status\nJohn,Smith,23/09/1980,CB3 5RR,Mortgage,190000,,,,12/07/2021,960,3.1,240,240,InitialPurchase";
        var file = CreateMockFormFile(csvContent);

        // Act
        var result = await _uploadController.UploadFinancialRecordsFile(file);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        dynamic response = okResult.Value;
        Assert.Equal(1, response.SuccessfulRecords);
        Assert.Equal(0, response.FailedRecords);

        // Verify data was actually saved to database
        Assert.Single(await _context.FinancialRecords.ToListAsync());
        var savedRecord = await _context.FinancialRecords
            .Include(fr => fr.Person)
            .FirstAsync();
        Assert.Equal("John", savedRecord.Person.FirstName);
        Assert.Equal("Mortgage", savedRecord.AccountType);
        Assert.Equal(190000, savedRecord.InitialAmount);
    }

    [Fact]
    public async Task UploadPeopleFile_Integration_WithInvalidApiKey_ReturnsUnauthorized()
    {
        // Arrange - No API key set
        var csvContent = "FirstName,Surname,Dob,Address,Postcode\nJohn,Smith,23/09/1980,15 Station Road,CB3 5RR";
        var file = CreateMockFormFile(csvContent);

        // Act
        var result = await _uploadController.UploadPeopleFile(file);

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result);

        // Verify no data was saved to database
        Assert.Empty(await _context.People.ToListAsync());
    }

    public void Dispose()
    {
        _context?.Database?.EnsureDeleted();
        _context?.Dispose();
    }
}