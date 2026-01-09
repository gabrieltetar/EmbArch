using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Embarch.Features.Workspace.ViewModels;
using Embarch.Features.Entity.ViewModels;

namespace Embarch.Features.MainWindow.Controls
{
    public partial class SideBarTabControl : UserControl
    {
        private readonly Storyboard _enterStoryboard;
        private readonly DoubleAnimation _labelFadeIn;
        private readonly DoubleAnimation _labelFadeOut;

        public SideBarTabControl()
        {
            InitializeComponent();
            Loaded += SideBarTabControl_Loaded;

            _enterStoryboard = (Storyboard)TryFindResource("ContentEnterStoryboard");

            _labelFadeIn = new DoubleAnimation(1, new Duration(TimeSpan.FromMilliseconds(200)));
            _labelFadeOut = new DoubleAnimation(0, new Duration(TimeSpan.FromMilliseconds(150)));
        }

        private void SideBarTabControl_Loaded(object? sender, RoutedEventArgs e)
        {
            // Set default content to the first pane and mark the button as checked
            ShowFirstContent();
            TabWorkspaceButton.IsChecked = true;
            TabEntityButton.IsChecked = false;

            // Initialize collapsed state
            VisualStateManager.GoToElementState(RootGrid, "Collapsed", false);
            // Ensure label containers are collapsed initially
            WorkspaceLabelContainer.Visibility = Visibility.Collapsed;
            EntityLabelContainer.Visibility = Visibility.Collapsed;
        }

        public static readonly DependencyProperty FirstContentProperty =
            DependencyProperty.Register("FirstContent", typeof(object), typeof(SideBarTabControl), new PropertyMetadata(null));

        public static readonly DependencyProperty SecondContentProperty =
            DependencyProperty.Register("SecondContent", typeof(object), typeof(SideBarTabControl), new PropertyMetadata(null));

        // Explicit ViewModel dependency properties remain for XAML consumers but no longer trigger code-behind DataContext changes
        public static readonly DependencyProperty WorkspaceViewModelProperty =
            DependencyProperty.Register(nameof(WorkspaceViewModel), typeof(WorkspaceViewModel), typeof(SideBarTabControl), new PropertyMetadata(null));

        public static readonly DependencyProperty EntityViewModelProperty =
            DependencyProperty.Register(nameof(EntityViewModel), typeof(EntityViewModel), typeof(SideBarTabControl), new PropertyMetadata(null));

        public object FirstContent
        {
            get => GetValue(FirstContentProperty);
            set => SetValue(FirstContentProperty, value);
        }

        public object SecondContent
        {
            get => GetValue(SecondContentProperty);
            set => SetValue(SecondContentProperty, value);
        }

        public WorkspaceViewModel WorkspaceViewModel
        {
            get => (WorkspaceViewModel)GetValue(WorkspaceViewModelProperty);
            set => SetValue(WorkspaceViewModelProperty, value);
        }

        public EntityViewModel EntityViewModel
        {
            get => (EntityViewModel)GetValue(EntityViewModelProperty);
            set => SetValue(EntityViewModelProperty, value);
        }

        private void TabWorkspaceButton_Click(object sender, RoutedEventArgs e)
        {
            AnimateIndicatorTo(TabWorkspaceButton);
            ShowFirstContent();
            TabWorkspaceButton.IsChecked = true;
            TabEntityButton.IsChecked = false;

            VisualStateManager.GoToElementState(RootGrid, "ItemSelected", true);
        }

        private void TabEntityButton_Click(object sender, RoutedEventArgs e)
        {
            AnimateIndicatorTo(TabEntityButton);
            ShowSecondContent();
            TabWorkspaceButton.IsChecked = false;
            TabEntityButton.IsChecked = true;

            VisualStateManager.GoToElementState(RootGrid, "ItemSelected", true);
        }

        private void ShowFirstContent()
        {
            // Content will be the WorkspaceViewModel; DataTemplate applied via Window resources
            PART_Content.Content = FirstContent ?? null;

            // Play enter animation
            _enterStoryboard?.Begin(PART_Content);
        }

        private void ShowSecondContent()
        {
            // Content will be the EntityViewModel; DataTemplate applied via Window resources
            PART_Content.Content = SecondContent ?? null;

            // Play enter animation
            _enterStoryboard?.Begin(PART_Content);
        }

        private void AnimateIndicatorTo(ToggleButton target)
        {
            if (target == null) return;

            // compute target Y based on index in stackpanel
            int index = ButtonsPanel.Children.IndexOf(target);
            double targetY = index * 48; // per-button vertical spacing (40 + margins)

            var anim = new DoubleAnimation(targetY, new Duration(TimeSpan.FromMilliseconds(260)))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            // IndicatorTransform is the named TranslateTransform in the XAML
            IndicatorTransform.BeginAnimation(TranslateTransform.YProperty, anim);

            // Animate label fade in/out
            if (target == TabWorkspaceButton)
            {
                WorkspaceLabelContainer.BeginAnimation(OpacityProperty, _labelFadeIn);
                EntityLabelContainer.BeginAnimation(OpacityProperty, _labelFadeOut);
            }
            else
            {
                WorkspaceLabelContainer.BeginAnimation(OpacityProperty, _labelFadeOut);
                EntityLabelContainer.BeginAnimation(OpacityProperty, _labelFadeIn);
            }
        }

        private void Sidebar_MouseEnter(object sender, RoutedEventArgs e)
        {
            // Expand labels on hover
            WorkspaceLabelContainer.Visibility = Visibility.Visible;
            EntityLabelContainer.Visibility = Visibility.Visible;
            WorkspaceLabelContainer.BeginAnimation(OpacityProperty, _labelFadeIn);
            EntityLabelContainer.BeginAnimation(OpacityProperty, _labelFadeIn);

            VisualStateManager.GoToElementState(RootGrid, "Expanded", true);
        }

        private void Sidebar_MouseLeave(object sender, RoutedEventArgs e)
        {
            // Collapse labels when not hovered
            WorkspaceLabelContainer.BeginAnimation(OpacityProperty, _labelFadeOut);
            EntityLabelContainer.BeginAnimation(OpacityProperty, _labelFadeOut);

            VisualStateManager.GoToElementState(RootGrid, "Collapsed", true);
            // Hide after animation completes
            WorkspaceLabelContainer.Visibility = Visibility.Collapsed;
            EntityLabelContainer.Visibility = Visibility.Collapsed;
        }
    }
}