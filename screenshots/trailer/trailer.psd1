# What compose.ps1 builds: the trailer's segments, in order. See ../guide/trailer.md.
# From and To are seconds in the recording, or an action from record.ps1's log plus an offset, such as 'drop+0.5'.
# Crop is x, y, width, height in recording pixels (leave it out for the whole recording). With CropFrom as well, the view
# zooms smoothly from CropFrom to Crop over the first Zoom seconds; both need the same shape. Crops shaped 1260 x 800
# (about 1.576 wide per 1 high) fill the video box. Speed above 1 plays the part faster.
# Step shows a numbered circle above the caption. Captions may hold <span class="result">..</span> for maroon.
@{
    # Made by record.ps1, kept outside the repo (guideline path: any folder works).
    Recording = 'D:\Photos\trailer\recording.mp4'
    # A photo you own for the Super hero art (no text, no app UI). Guideline path.
    HeroPhoto = 'D:\Photos\data\Nature\DSC_3001.jpg'   # the sunflower, made by ../guide/make-sample-data.ps1
    Fps       = 30
    Fade      = 0.3   # cross-fade between segments, seconds
    Zoom      = 0.8   # length of a CropFrom -> Crop zoom, seconds

    # Views in record.ps1's layout: Explorer without its side pane plus the app, then parts of the app.
    #   drag   165, 0, 1340, 792      app   628, 0, 1182, 750      list  632, 170, 870, 552
    #   panel  960, 100, 850, 540     header 628, 60, 680, 431     done  700, 70, 725, 460
    Segments = @(
        @{ Card = '..\store\1-result.html'; Seconds = 3 }
        @{ Step = 1; Caption = 'Drop in a whole folder'; From = 'drag-1.3'; To = 'drop+0.5'; Crop = 165, 0, 1340, 792 }
        @{ Step = 2; Caption = 'Include its sub-folders'; From = 'drop+0.5'; To = 'expand+1'; CropFrom = 628, 0, 1182, 750; Crop = 632, 170, 870, 552 }
        @{ Step = 3; Caption = 'Pick size and format'; From = 'resize-open-1'; To = 'format+0.8'; CropFrom = 632, 170, 870, 552; Crop = 960, 100, 850, 540; Speed = 1.25 }
        @{ Step = 4; Caption = 'Preview and set the quality'; From = 'preview-1'; To = 'slider-low+1.8'; CropFrom = 960, 100, 850, 540; Crop = 628, 0, 1182, 750; Speed = 1.25 }
        @{ Step = 4; Caption = 'See the <span class="result">new size</span> live'; From = 'slider-low+1.8'; To = 'slider-set+2.4'; CropFrom = 628, 0, 1182, 750; Crop = 628, 60, 680, 431 }
        @{ Step = 5; Caption = 'Compress all in one click'; From = 'back-1'; To = 'compress+1.5'; Crop = 628, 0, 1182, 750 }
        @{ Step = 5; Caption = 'Compress all in one click'; From = 'compress+1.5'; To = 'done-0.2'; Crop = 628, 0, 1182, 750; Speed = 6 }
        @{ Step = 5; Caption = 'Compress all in one click'; From = 'done-0.2'; To = 'done+2.8'; CropFrom = 628, 0, 1182, 750; Crop = 700, 70, 725, 460 }
        @{ Card = 'end.html'; Seconds = 3 }
    )
}
