using FamilyTree.API.Controllers;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Queries;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace FamilyTree.Tests;

public class ControllerTests
{
    [Fact]
    public async Task FamiliesController_GetFamily_ReturnsNotFound_WhenMissing()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetFamilyByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FamilyDto?)null);

        var controller = new FamiliesController(mediator.Object);

        var result = await controller.GetFamily(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DocumentsController_GetAll_ReturnsOk()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetAllDocumentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DocumentDto> { new() { Id = Guid.NewGuid(), DocumentName = "Doc" } });

        var controller = new DocumentsController(mediator.Object);

        var result = await controller.GetAllDocuments();

        result.Should().BeOfType<OkObjectResult>();
    }
}
