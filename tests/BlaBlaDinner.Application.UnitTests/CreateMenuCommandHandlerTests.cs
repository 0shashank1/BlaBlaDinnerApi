using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Menus.Commands.CreateMenu;
using BlaBlaDinner.Domain.MenuAggregate;
using Moq;

namespace BlaBlaDinner.Application.UnitTests;

public class CreateMenuCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldCreateAndPersistMenu()
    {
        var menuRepository = new Mock<IMenuRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var dateTimeProvider = new Mock<IDateTimeProvider>();
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        dateTimeProvider.Setup(x => x.UtcNow).Returns(now);

        var handler = new CreateMenuCommandHandler(
            menuRepository.Object,
            unitOfWork.Object,
            dateTimeProvider.Object);

        var command = new CreateMenuCommand(
            Guid.NewGuid().ToString(),
            "Menu",
            "Desc",
            new List<MenuSectionCommand>
            {
                new("Section", "Section desc", new List<MenuItemCommand>
                {
                    new("Item", "Item desc")
                })
            });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal("Menu", result.Value.Name);
        Assert.Equal(now, result.Value.CreatedDateTime);
        menuRepository.Verify(x => x.AddAsync(It.IsAny<Menu>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
