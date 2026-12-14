using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml;
namespace Deskchin.Ui;

/// <summary>The parts of MainWindow.axaml that code talks to.</summary>
public partial class MainWindow
{
    void InitializeComponent() => AvaloniaXamlLoader.Load(this);
    internal T Part<T>([System.Runtime.CompilerServices.CallerMemberName] string name = "") where T : Control => this.FindControl<T>(name)!;

    Avalonia.Controls.Grid Root => Part<Avalonia.Controls.Grid>(); Avalonia.Controls.Grid Picker => Part<Avalonia.Controls.Grid>(); Avalonia.Controls.Grid Preview => Part<Avalonia.Controls.Grid>(); Avalonia.Controls.Grid Maker => Part<Avalonia.Controls.Grid>(); Avalonia.Controls.Grid GroupScreen => Part<Avalonia.Controls.Grid>(); Avalonia.Controls.Grid Board => Part<Avalonia.Controls.Grid>();
    Image Glow => Part<Image>(); Image Mark => Part<Image>(); Image Wordmark => Part<Image>();
    DockPanel Header => Part<DockPanel>();
    Border ThemeBox => Part<Border>(); Border MonitorBox => Part<Border>(); Border Notice => Part<Border>();
    RadioButton GlassChoice => Part<RadioButton>(); RadioButton GraphiteChoice => Part<RadioButton>();
    Button LanguageButton => Part<Button>(); Button MakeOwn => Part<Button>(); Button GroupsButton => Part<Button>(); Button OnlyIcons => Part<Button>(); Button PutBackHome => Part<Button>(); Button ArrangeButton => Part<Button>(); Button PutBackButton => Part<Button>(); Button BackButton => Part<Button>(); Button EditOwn => Part<Button>(); Button EditGroups => Part<Button>(); Button SaveLayout => Part<Button>(); Button CancelLayout => Part<Button>(); Button DeleteLayout => Part<Button>(); Button RemoveArea => Part<Button>(); Button GroupsDone => Part<Button>(); Button NewGroupButton => Part<Button>(); Button RetryButton => Part<Button>(); Button NoticeButton => Part<Button>();
    StackPanel MonitorTabs => Part<StackPanel>(); StackPanel GroupList => Part<StackPanel>(); StackPanel AreaDetails => Part<StackPanel>(); StackPanel TroubleScreen => Part<StackPanel>();
    TextBlock Question => Part<TextBlock>(); TextBlock Found => Part<TextBlock>(); TextBlock MapHint => Part<TextBlock>(); TextBlock LookNote => Part<TextBlock>(); TextBlock BackText => Part<TextBlock>(); TextBlock LayoutName => Part<TextBlock>(); TextBlock LayoutNote => Part<TextBlock>(); TextBlock SystemNote => Part<TextBlock>(); TextBlock MakerHint => Part<TextBlock>(); TextBlock MakerTitle => Part<TextBlock>(); TextBlock NameLabel => Part<TextBlock>(); TextBlock QuickLabel => Part<TextBlock>(); TextBlock AreasLabel => Part<TextBlock>(); TextBlock WhatLabel => Part<TextBlock>(); TextBlock FillLabel => Part<TextBlock>(); TextBlock AreaNote => Part<TextBlock>(); TextBlock StayNote => Part<TextBlock>(); TextBlock GroupsTitle => Part<TextBlock>(); TextBlock GroupsHint => Part<TextBlock>(); TextBlock EmptyLabel => Part<TextBlock>(); TextBlock TroubleText => Part<TextBlock>(); TextBlock NoticeText => Part<TextBlock>();
    ScrollViewer LayoutScroll => Part<ScrollViewer>(); ScrollViewer BoardScroll => Part<ScrollViewer>();
    UniformGrid LayoutGrid => Part<UniformGrid>();
    DesktopMap Map => Part<DesktopMap>(); DesktopMap MakerMap => Part<DesktopMap>();
    CheckBox LookSwitch => Part<CheckBox>();
    AreaCanvas Canvas => Part<AreaCanvas>();
    TextBox LayoutNameBox => Part<TextBox>(); TextBox NewGroupBox => Part<TextBox>();
    WrapPanel QuickPanel => Part<WrapPanel>(); WrapPanel AreaPanel => Part<WrapPanel>(); WrapPanel WhatPanel => Part<WrapPanel>(); WrapPanel FillPanel => Part<WrapPanel>(); WrapPanel EmptyBoard => Part<WrapPanel>();
}
