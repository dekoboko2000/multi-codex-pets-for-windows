using System.Drawing;
using System.Windows;
using MultiCodexPets.Windows.Models;
using MultiCodexPets.Windows.Services;
using Forms = System.Windows.Forms;

namespace MultiCodexPets.Windows;

public sealed class TrayController : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly PetDiscoveryService _petDiscoveryService = new();
    private readonly Dictionary<string, PetWindow> _visiblePets = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<PetPackage> _pets = Array.Empty<PetPackage>();
    private AnimationState _animationState = AnimationState.Idle;
    private double _scale = 1.0;
    private bool _walkAround;
    private bool _disposed;

    public TrayController()
    {
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Multi Codex Pets",
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => ToggleFirstPet();
    }

    public void Start()
    {
        RefreshPets();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var window in _visiblePets.Values.ToArray())
        {
            window.Close();
        }

        _visiblePets.Clear();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }

    private void RefreshPets()
    {
        _pets = _petDiscoveryService.DiscoverPets();
        foreach (var id in _visiblePets.Keys.Except(_pets.Select(p => p.Id), StringComparer.OrdinalIgnoreCase).ToArray())
        {
            HidePet(id);
        }

        BuildMenu();
    }

    private void BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();

        var visiblePets = new Forms.ToolStripMenuItem("Visible Pets");
        if (_pets.Count == 0)
        {
            visiblePets.DropDownItems.Add(new Forms.ToolStripMenuItem("No pets found") { Enabled = false });
        }
        else
        {
            foreach (var pet in _pets)
            {
                var item = new Forms.ToolStripMenuItem(pet.DisplayName)
                {
                    Checked = _visiblePets.ContainsKey(pet.Id),
                    CheckOnClick = false,
                    ToolTipText = pet.Description ?? pet.SpritesheetPath
                };
                item.Click += (_, _) => TogglePet(pet);
                visiblePets.DropDownItems.Add(item);
            }
        }

        menu.Items.Add(visiblePets);

        var animationMenu = new Forms.ToolStripMenuItem("Animation");
        foreach (var state in Enum.GetValues<AnimationState>())
        {
            var item = new Forms.ToolStripMenuItem(state.ToString())
            {
                Checked = state == _animationState
            };
            item.Click += (_, _) =>
            {
                _animationState = state;
                foreach (var window in _visiblePets.Values)
                {
                    window.AnimationState = state;
                }

                BuildMenu();
            };
            animationMenu.DropDownItems.Add(item);
        }

        menu.Items.Add(animationMenu);

        var scaleMenu = new Forms.ToolStripMenuItem("Scale");
        foreach (var option in new[] { 0.5, 0.75, 1.0, 1.5, 2.0, 3.0 })
        {
            var item = new Forms.ToolStripMenuItem($"{option:0.##}x")
            {
                Checked = Math.Abs(option - _scale) < 0.001
            };
            item.Click += (_, _) =>
            {
                _scale = option;
                foreach (var window in _visiblePets.Values)
                {
                    window.PetScale = option;
                }

                BuildMenu();
            };
            scaleMenu.DropDownItems.Add(item);
        }

        menu.Items.Add(scaleMenu);

        var walkItem = new Forms.ToolStripMenuItem("Walk Around")
        {
            Checked = _walkAround
        };
        walkItem.Click += (_, _) =>
        {
            _walkAround = !_walkAround;
            foreach (var window in _visiblePets.Values)
            {
                window.IsRoaming = _walkAround;
            }

            BuildMenu();
        };
        menu.Items.Add(walkItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var refreshItem = new Forms.ToolStripMenuItem("Refresh Pets");
        refreshItem.Click += (_, _) => RefreshPets();
        menu.Items.Add(refreshItem);

        var openCustomFolder = new Forms.ToolStripMenuItem("Open Custom Pets Folder");
        openCustomFolder.Click += (_, _) => OpenCustomPetsFolder();
        menu.Items.Add(openCustomFolder);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var exitItem = new Forms.ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => System.Windows.Application.Current.Shutdown();
        menu.Items.Add(exitItem);

        var oldMenu = _notifyIcon.ContextMenuStrip;
        _notifyIcon.ContextMenuStrip = menu;
        oldMenu?.Dispose();
    }

    private void ToggleFirstPet()
    {
        var first = _pets.FirstOrDefault();
        if (first is not null)
        {
            TogglePet(first);
        }
    }

    private void TogglePet(PetPackage pet)
    {
        if (_visiblePets.ContainsKey(pet.Id))
        {
            HidePet(pet.Id);
        }
        else
        {
            ShowPet(pet);
        }

        BuildMenu();
    }

    private void ShowPet(PetPackage pet)
    {
        try
        {
            var window = new PetWindow(pet)
            {
                AnimationState = _animationState,
                PetScale = _scale,
                IsRoaming = _walkAround
            };
            window.Closed += (_, _) =>
            {
                _visiblePets.Remove(pet.Id);
                BuildMenu();
            };
            _visiblePets[pet.Id] = window;
            window.Show();
        }
        catch (Exception ex)
        {
            Forms.MessageBox.Show($"Could not show {pet.DisplayName}.\n\n{ex.Message}", "Multi Codex Pets", Forms.MessageBoxButtons.OK, Forms.MessageBoxIcon.Error);
        }
    }

    private void HidePet(string id)
    {
        if (!_visiblePets.Remove(id, out var window))
        {
            return;
        }

        window.Close();
    }

    private static void OpenCustomPetsFolder()
    {
        var codexHome = Environment.GetEnvironmentVariable("CODEX_HOME");
        var root = !string.IsNullOrWhiteSpace(codexHome)
            ? Path.Combine(Environment.ExpandEnvironmentVariables(codexHome), "pets")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex", "pets");

        Directory.CreateDirectory(root);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = root,
            UseShellExecute = true
        });
    }
}
