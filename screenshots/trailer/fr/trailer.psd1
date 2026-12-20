# The French trailer: the same segments as ../trailer.psd1, which explains the settings, with French captions and cards.
# Record with record.ps1 -Language fr -Region fr-FR, so numbers show with a decimal comma as on a French PC,
# then compose with -Config screenshots\trailer\fr\trailer.psd1.
@{
    Language  = 'fr'   # out\fr
    # Made by record.ps1, kept outside the repo (guideline path: any folder works).
    Recording = 'D:\Photos\trailer\fr\recording.mp4'
    # A photo you own for the Super hero art (no text, no app UI). Guideline path.
    HeroPhoto = 'D:\Photos\data\Nature\DSC_3001.jpg'   # the sunflower, made by ../guide/make-sample-data.ps1
    Fps       = 30
    Fade      = 0.3   # cross-fade between segments, seconds
    Zoom      = 0.8   # length of a CropFrom -> Crop zoom, seconds

    # Views in record.ps1's layout: Explorer without its side pane plus the app, then parts of the app.
    #   drag   165, 0, 1340, 792      app   628, 0, 1182, 750      list  632, 170, 870, 552
    #   panel  960, 100, 850, 540     header 628, 60, 680, 431     done  700, 70, 725, 460
    Segments = @(
        @{ Card = '..\store\fr\1-result.html'; Seconds = 3 }
        @{ Step = 1; Caption = 'Déposez un dossier entier'; From = 'drag-1.3'; To = 'drop+0.5'; Crop = 165, 0, 1340, 792 }
        @{ Step = 2; Caption = 'Incluez les<br>sous-dossiers'; From = 'drop+0.5'; To = 'expand+1'; CropFrom = 628, 0, 1182, 750; Crop = 632, 170, 870, 552 }
        @{ Step = 3; Caption = 'Choisissez taille et format'; From = 'resize-open-1'; To = 'format+0.8'; CropFrom = 632, 170, 870, 552; Crop = 960, 100, 850, 540; Speed = 1.25 }
        @{ Step = 4; Caption = 'Prévisualisez et réglez la qualité'; From = 'preview-1'; To = 'slider-low+1.8'; CropFrom = 960, 100, 850, 540; Crop = 628, 0, 1182, 750; Speed = 1.25 }
        @{ Step = 4; Caption = '<span class="result">Nouvelle taille</span> en direct'; From = 'slider-low+1.8'; To = 'slider-set+2.4'; CropFrom = 628, 0, 1182, 750; Crop = 628, 60, 680, 431 }
        @{ Step = 5; Caption = 'Tout compresser en un clic'; From = 'back-1'; To = 'compress+1.5'; Crop = 628, 0, 1182, 750 }
        @{ Step = 5; Caption = 'Tout compresser en un clic'; From = 'compress+1.5'; To = 'done-0.2'; Crop = 628, 0, 1182, 750; Speed = 6 }
        @{ Step = 5; Caption = 'Tout compresser en un clic'; From = 'done-0.2'; To = 'done+2.8'; CropFrom = 628, 0, 1182, 750; Crop = 700, 70, 725, 460 }
        @{ Card = 'fr\end.html'; Seconds = 3 }
    )
}