using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
namespace AlMithaq;
public static class ControlMappings
{
#if ANDROID
        private static void AlignSearchText(Android.Views.View view)
        {
            if (view is Android.Widget.EditText input)
            {
                input.Gravity = Android.Views.GravityFlags.Right | Android.Views.GravityFlags.CenterVertical;
                input.TextAlignment = Android.Views.TextAlignment.Gravity;
                input.TextDirection = Android.Views.TextDirection.FirstStrongRtl;
            }
            if (view is Android.Views.ViewGroup group)
                for (var i = 0; i < group.ChildCount; i++)
                    if (group.GetChildAt(i) is { } child) AlignSearchText(child);
        }
#endif
        private static void UpdateSearchIcons(ISearchBarHandler handler, Microsoft.Maui.Graphics.Color? color)
        {
            color ??= Shared.Controls.Ui.Ink;
#if ANDROID
            var tint = Android.Content.Res.ColorStateList.ValueOf(color.ToPlatform());
            void Tint(Android.Views.View native)
            {
                if (native is Android.Widget.ImageView image) image.ImageTintList = tint;
                if (native is Android.Views.ViewGroup group)
                    for (var i = 0; i < group.ChildCount; i++)
                        if (group.GetChildAt(i) is { } child) Tint(child);
            }
            Tint(handler.PlatformView);
#elif IOS
            var tint = color.ToPlatform();
            var search = handler.PlatformView;
            search.TintColor = tint;
            foreach (var item in new[] {
                (UIKit.UISearchBarIcon.Search, "magnifyingglass"),
                (UIKit.UISearchBarIcon.Clear, "xmark.circle.fill") })
            {
                using var image = UIKit.UIImage.GetSystemImage(item.Item2);
                if (image is not null)
                    search.SetImageforSearchBarIcon(image.ApplyTintColor(tint, UIKit.UIImageRenderingMode.AlwaysOriginal), item.Item1, UIKit.UIControlState.Normal);
            }
#endif
        }
        public static void ControlsBackground()
        {
            foreach(var key in new[]{"AlMithaqSwitchPalette","IsOn","ThumbColor","TrackColor","IsEnabled"})
                SwitchHandler.Mapper.AppendToMapping(key,(handler,view)=>{
                    if(view is Switch toggle)Shared.Controls.TogglePalette.Register(toggle);
#if IOS
                    handler.PlatformView.Transform = CoreGraphics.CGAffineTransform.MakeScale(.72f, .72f);
#endif
                });


            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(nameof(Entry), (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.TextAlignment = UIKit.UITextAlignment.Right;
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                handler.PlatformView.Layer.BorderWidth = 0;
#endif
            });

            SearchBarHandler.Mapper.AppendToMapping(nameof(SearchBar.TextColor), (handler, view) => UpdateSearchIcons(handler, view.TextColor));
            Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping(nameof(SearchBarHandler), (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                AlignSearchText(handler.PlatformView);
#elif IOS
                if (view is SearchBar managed)
                    AlMithaq.Shared.Controls.Ui.ThemeProperty(managed, SearchBar.BackgroundColorProperty, "AppPaper");
                var search = handler.PlatformView;
                search.SearchBarStyle = UIKit.UISearchBarStyle.Minimal;
                search.BackgroundImage = new UIKit.UIImage();
                search.BackgroundColor = UIKit.UIColor.Clear;
                search.SearchTextField.BackgroundColor = UIKit.UIColor.Clear;
                search.SearchTextField.TextAlignment = UIKit.UITextAlignment.Right;
                search.SearchTextField.BorderStyle = UIKit.UITextBorderStyle.None;
                search.SearchTextField.Layer.BorderWidth = 0;
#endif
                UpdateSearchIcons(handler, view.TextColor);
            });



            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping(nameof(PickerHandler), (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
#endif
            });



            Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping(nameof(EditorHandler), (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
#endif
            });


            Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping(nameof(DatePickerHandler), (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                if (view is DatePicker picker)
                {
                    Shared.Controls.Ui.ThemeProperty(picker, DatePicker.TextColorProperty, "AppInk");
                    picker.MinimumHeightRequest = 44;
                    if (picker.HeightRequest < 0) picker.HeightRequest = 44;
                }
                handler.PlatformView.TextAlignment = UIKit.UITextAlignment.Right;
#endif
            });

            Microsoft.Maui.Handlers.TimePickerHandler.Mapper.AppendToMapping(nameof(TimePickerHandler), (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                if (view is TimePicker picker)
                {
                    Shared.Controls.Ui.ThemeProperty(picker, TimePicker.TextColorProperty, "AppInk");
                    picker.MinimumHeightRequest = 44;
                    if (picker.HeightRequest < 0) picker.HeightRequest = 44;
                }
                handler.PlatformView.TextAlignment = UIKit.UITextAlignment.Right;
#endif
            });

#if IOS
            foreach (var key in new[] { nameof(Slider.ThumbColor), nameof(SliderHandler) })
                SliderHandler.Mapper.AppendToMapping(key, (handler, view) =>
                {
                    using var renderer = new UIKit.UIGraphicsImageRenderer(new CoreGraphics.CGSize(14, 14));
                    var thumb = renderer.CreateImage(context =>
                    {
                        var color = view.ThumbColor;
                        (color is null ? UIKit.UIColor.FromRGB(178, 138, 67) :
                            new UIKit.UIColor((nfloat)color.Red, (nfloat)color.Green, (nfloat)color.Blue, (nfloat)color.Alpha)).SetFill();
                        UIKit.UIBezierPath.FromOval(new CoreGraphics.CGRect(0, 0, 14, 14)).Fill();
                    });
                    handler.PlatformView.SetThumbImage(thumb, UIKit.UIControlState.Normal);
                    handler.PlatformView.SetThumbImage(thumb, UIKit.UIControlState.Highlighted);
                });
            foreach (var key in new[] { nameof(Button.ContentLayout), nameof(Button.ImageSource), nameof(Button.FlowDirection), nameof(ButtonHandler) })
                ButtonHandler.Mapper.AppendToMapping(key, (handler, view) =>
                {
                    if (view is not Button button || button.ImageSource is null || string.IsNullOrEmpty(button.Text)) return;
                    // Keep Arabic text shaping while making native image/title placement deterministic.
                    handler.PlatformView.SemanticContentAttribute = UIKit.UISemanticContentAttribute.ForceLeftToRight;
                    if (handler.PlatformView.Configuration is not { } config) return;
                    config.ImagePadding = (nfloat)Math.Max(5, button.ContentLayout.Spacing);
                    config.ImagePlacement = button.ContentLayout.Position == Button.ButtonContentLayout.ImagePosition.Right
                        ? UIKit.NSDirectionalRectEdge.Trailing : UIKit.NSDirectionalRectEdge.Leading;
                    handler.PlatformView.Configuration = config;
                });
#endif


        }
    }
