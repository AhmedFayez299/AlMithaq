using AlMithaq.Shared.Controls;
namespace AlMithaq.Features.Mosques;

// External Maps URLs need no Places key and no embedded map SDK.
public sealed class MosquesPage:ContentPage
{
    public MosquesPage()
    {
        Ui.Page(this,"المساجد القريبة");
        var illustration=new Image{Source="home_mosques.png",HeightRequest=110,Aspect=Aspect.AspectFit};
        var body=Ui.Stack(illustration,Ui.Label("إلى أقرب بيتٍ من بيوت الله",20,true),
#if IOS
            Ui.Label("اعثر على المساجد القريبة، واستعرض مواقعها واتجاهات الوصول إليها في تطبيق الخرائط الذي تختاره.",15),
#else
            Ui.Label("اعثر على المساجد القريبة، واستعرض مواقعها واتجاهات الوصول إليها في خرائط Google.",15),
#endif
            Ui.Label("يفتح البحث في تطبيق الخرائط أو المتصفح، ويعتمد على موقعك وإعدادات الخرائط.",14),
#if IOS
            Ui.AsyncButton("البحث عن المساجد في الخريطة", ChooseMapAsync),
#else
            Ui.AsyncButton("البحث عن المساجد في Google Maps",async()=>await Launcher.Default.OpenAsync(new Uri("https://www.google.com/maps/search/?api=1&query=mosques+near+me"))),
#endif
            Ui.Label("هذا البحث يفتح تطبيق الخرائط أو المتصفح. لا يغيّر موقع مواقيت الصلاة المحفوظ في الميثاق.",12));
        body.Padding=18;body.Spacing=14;Content=new ScrollView{Content=body};
    }
#if IOS
    private async Task ChooseMapAsync()
    {
        var choice = await PopupSheet.ChooseAsync(this, "اختر تطبيق الخرائط", "Google Maps", "Apple Maps");
        if (choice == "Apple Maps")
            await Launcher.Default.OpenAsync(new Uri("maps://?q=mosques+near+me"));
        else if (choice == "Google Maps")
        {
            var native = new Uri("comgooglemaps://?q=mosques+near+me");
            if (await Launcher.Default.CanOpenAsync(native)) await Launcher.Default.OpenAsync(native);
            else await Launcher.Default.OpenAsync(new Uri("https://www.google.com/maps/search/?api=1&query=mosques+near+me"));
        }
    }
#endif

}

