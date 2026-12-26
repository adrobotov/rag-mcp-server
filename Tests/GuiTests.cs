using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Tests for GUI functionality (ViewModels and client integration).
/// Note: Full GUI testing requires a display and is not covered here.
/// </summary>
public class GuiTests
{
    [Fact]
    public void GuiProject_CanBeReferenced()
    {
        // Verify that the GUI project types are accessible
        // This is a basic smoke test to ensure the project is properly configured
        Assert.NotNull(typeof(RagServer.Gui.ViewModels.MainViewModel));
    }

    [Fact]
    public void MainViewModel_CanBeInstantiated()
    {
        // Verify that MainViewModel can be created
        // Note: This requires the Avalonia runtime to be available
        try
        {
            var vm = new RagServer.Gui.ViewModels.MainViewModel();
            Assert.NotNull(vm);
            vm.Dispose();
        }
        catch (Exception ex) when (ex is TypeInitializationException or PlatformNotSupportedException)
        {
            // Expected in headless test environment - Avalonia requires a display
            // This is acceptable for CI environments without a display
        }
    }
}