using System.Collections;
using Altec.Api.Exceptions;
using Altec.Api.Records;
using SkiaSharp;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.QrCode.Internal;
using ZXing.SkiaSharp.Rendering;

namespace Altec.Api.Domain.Tspl;

public class TsplRender
{
    private const double PrinterDpi = 300.0;

    private static readonly SKTypeface LabelTypeface = SKTypeface.FromFile("./Resource/Fonts/RobotoCondensed-Variable.ttf") ?? SKTypeface.Default;

    private static bool IsCausedByInvalidTspl(Exception ex) => ex is InvalidInputException || ex is ArgumentException || ex is System.FormatException || ex is OverflowException;

    public (byte[], float, float) Render(IReadOnlyList<TsplDrawCommand> commands, bool showBlockOutline, Dictionary<string, string> images)
    {
        var sizeCommand = commands.FirstOrDefault(command => command.Name == "SIZE")
            ?? throw new TsplRenderException(0, "SIZE command must be present");

        int width;
        int height;
        float previewWdith;
        float previewHeight;

        try
        {
            RequireArguments(sizeCommand, 1);
            var widthMm = float.Parse(sizeCommand.Arguments[0]);
            var heightMm = float.Parse(sizeCommand.Arguments[1]);

            width = Mm2Dots(widthMm);
            height = Mm2Dots(heightMm);
            previewWdith = widthMm;
            previewHeight = heightMm;
        }
        catch (Exception ex) when (IsCausedByInvalidTspl(ex))
        {
            throw new TsplRenderException(sizeCommand.LineNumber, ex);
        }

        return (CreateBitMap(width, height, commands, showBlockOutline, images), previewWdith, previewHeight);
    }

    private int Mm2Dots(float mm)
    {
        return Convert.ToInt32(mm / 25.4 * PrinterDpi);
    }
    
    private byte[] CreateBitMap(int width, int height, IReadOnlyList<TsplDrawCommand> commands, bool showBlockOutline, Dictionary<string, string> images)
    {
        SKBitmap bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);

        var directionCommand = commands.FirstOrDefault(command => command.Name == "DIRECTION");
        if (directionCommand != null) 
        {
            try
            {
                RotateBitMap(directionCommand, canvas, width, height);
            }
            catch (Exception ex) when (IsCausedByInvalidTspl(ex))
            {
                throw new TsplRenderException(directionCommand.LineNumber, ex);
            }
        }
        
        foreach (var command in commands)
        {
            try
            {
                switch (command.Name)
                {
                    case "TEXT":
                        DrawTextCommand(command, canvas);
                        break;
                    case "BAR":
                        DrawBarCommand(command, canvas);
                        break;
                    case "BOX":
                        DrawBoxCommand(command, canvas);
                        break;
                    case "CIRCLE":
                        DrawCircleCommand(command, canvas);
                        break;
                    case "BARCODE":
                        DrawBarcodeCommand(command, canvas);
                        break;
                    case "QRCODE":
                        DrawQrcodeCommand(command, canvas);
                        break;
                    case "PUTBMP":
                        DrawBmpCommand(command, canvas, images);
                        break;
                    case "BLOCK":
                        DrawBlockCommand(command, canvas, showBlockOutline);
                        break;
                }
            }
            catch (Exception ex) when (IsCausedByInvalidTspl(ex))
            {
                throw new TsplRenderException(command.LineNumber, ex);
            }
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        
        return data.ToArray();
    }

    private void RotateBitMap(TsplDrawCommand command, SKCanvas canvas, int width, int height)
    {
        RequireArguments(command, 1);
        var direction = int.Parse(command.Arguments[0]);
        var mirror = int.Parse(command.Arguments[1]);
        var xPivot = width / 2f;
        var yPivot = height / 2f;

        if (direction == 1) canvas.RotateDegrees(180, xPivot, yPivot);
        if (mirror == 1)
        {
            canvas.Translate(width, 0);
            canvas.Scale(-1, 1);
        }   
    }
    
    private void DrawTextCommand(TsplDrawCommand command, SKCanvas canvas)
    {  
        RequireArguments(command, 6);
        const double baseDotHeight = 3.6;
        const double pointsPerInch = 72.0;
        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);
        var printerFont = int.Parse(command.Arguments[2]);
        var yScale = int.Parse(command.Arguments[5]);
        var rotation = int.Parse(command.Arguments[3]);
        var text = command.Arguments[^1];

        var fontSize = printerFont < 1
            ? (int)(yScale * (PrinterDpi / pointsPerInch))
            : (int)(baseDotHeight * yScale);

        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true
        };

        using var font = new SKFont
        {
            Typeface = LabelTypeface,
            Size = fontSize,
            Embolden = true
        };
        
        font.GetFontMetrics(out var metrics);
        var yBaseline = y + Math.Abs(metrics.Ascent);

        canvas.Save();
        if (rotation > 0)
            canvas.RotateDegrees(rotation, x, y);
        
        canvas.DrawText(text, x, yBaseline, font, paint);
        canvas.Restore();
    }
    
    private void DrawBarCommand(TsplDrawCommand command, SKCanvas canvas)
    {
        RequireArguments(command, 3);
        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);
        var width = int.Parse(command.Arguments[2]);
        var height = int.Parse(command.Arguments[3]);

        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            Style = SKPaintStyle.Fill
        };
        
        canvas.DrawRect(x, y, width, height, paint);
    }
    
    private void DrawBoxCommand(TsplDrawCommand command, SKCanvas canvas)
    {
        RequireArguments(command, 4);
        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);
        var xEnd = int.Parse(command.Arguments[2]);
        var yEnd = int.Parse(command.Arguments[3]);
        var width = xEnd - x;
        var height = yEnd - y;
        float radius = 0;

        if (command.Arguments.Count > 5) radius = int.Parse(command.Arguments[5]);

        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = int.Parse(command.Arguments[4])
        };

        canvas.DrawRoundRect(x, y, width, height, radius, radius, paint);
    }

    private void DrawCircleCommand(TsplDrawCommand command, SKCanvas canvas)
    {
        RequireArguments(command, 3);
        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);
        var diameter = int.Parse(command.Arguments[2]);
        var radius = diameter / 2;
        var centerX = x + radius;
        var centerY = y + radius;

        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = int.Parse(command.Arguments[3])
        };
        
        canvas.DrawCircle(centerX, centerY, diameter / 2, paint);
    }

    private void DrawBlockCommand(TsplDrawCommand command, SKCanvas canvas, bool showBlockOutline)
    {
        var (x, y, width, height, rotation, fontSize, align, text) = ParseBlockArguments(command);
    
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var font = new SKFont { Typeface = LabelTypeface, Size = fontSize, Embolden = true };

        canvas.Save();

        if (rotation > 0)
            canvas.RotateDegrees(rotation, x, y);

        DrawWrappedText(canvas, font, paint, text, x, y, width, fontSize, rotation, align);
        
        if (showBlockOutline)
            DrawBlockOutline(canvas, x, y, width, height);

        canvas.Restore();
    }

    private (float x, float y, float width, float height, float rotation, float fontSize, int algin, string text) ParseBlockArguments(TsplDrawCommand command)
    {
        RequireArguments(command, 8);
        const double baseDotHeight = 3.6;
        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);
        var width = int.Parse(command.Arguments[2]);
        var height = int.Parse(command.Arguments[3]);
        var rotation = int.Parse(command.Arguments[5]);
        var yScale = int.Parse(command.Arguments[7]);
        var text = command.Arguments[^1];
        var fontSize = (int)(baseDotHeight * yScale);
        var align = command.Arguments.Count >= 11
            ? int.Parse(command.Arguments[9])
            : 0;
        
        return (x, y, width, height, rotation, fontSize, align, text);
    } 

    private void DrawWrappedText(SKCanvas canvas, SKFont font, SKPaint paint, string text, float x, float y,
        float blockWidth, float fontSize, float rotation, int align)
    {
        var currentLine = "";
        font.GetFontMetrics(out var metrics);
        var yCursor = y + Math.Abs(metrics.Ascent) * 0.7f;
        
        foreach (var word in text.Split(" "))
        {
            if (font.MeasureText(currentLine + word) >= blockWidth)
            {
                var drawX = align == 2
                    ? x + (blockWidth - font.MeasureText(currentLine)) / 2
                    : x;
                canvas.DrawText(currentLine, drawX, yCursor, font, paint);
                yCursor += fontSize * 1.2f;
                currentLine = word + " ";
            }
            else
                currentLine += word + " ";
        }
        if (!string.IsNullOrEmpty(currentLine))
        {
            var drawX = align == 2
                ? x + (blockWidth - font.MeasureText(currentLine)) / 2
                : x;
            canvas.DrawText(currentLine, drawX, yCursor, font, paint);
        }
    }

    private void DrawBlockOutline(SKCanvas canvas, float x, float y, float blockWidth, float blockHeight)
    {
        using var outlinePaint = new SKPaint
        {
            Color = SKColors.Red,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1
        };
        canvas.DrawRect(x, y, blockWidth, blockHeight, outlinePaint);
    }
    
    private void DrawQrcodeCommand(TsplDrawCommand command, SKCanvas canvas)
    {
        RequireArguments(command, 6);
        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);
        var correctionLevel = command.Arguments[2];
        var cellWidth = int.Parse(command.Arguments[3]);
        var rotation = int.Parse(command.Arguments[5]);
        var content = command.Arguments[^1];

        var writer = new BarcodeWriter<SKBitmap>
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions 
            {
                Margin = 4,
                ErrorCorrection = correctionLevel switch
                { 
                    "L" => ErrorCorrectionLevel.L,
                    "M" => ErrorCorrectionLevel.M,
                    "Q" => ErrorCorrectionLevel.Q,
                    "H" => ErrorCorrectionLevel.H,
                    _ => throw new ArgumentException($"Unknown QR code error correction level '{correctionLevel}'. Expected L, M, Q, or H.")
                }
            },
            Renderer = new SKBitmapRenderer()
        };

        var bitMatrix = writer.Encode(content);
        var qrSize = cellWidth * bitMatrix.Width;

        writer.Options.Width = qrSize;
        writer.Options.Height = qrSize;

        var qrBitmap = writer.Write(content);

        canvas.Save();
        
        if (rotation > 0)
            canvas.RotateDegrees(rotation, x, y);
        
        canvas.DrawBitmap(qrBitmap, x, y);
        canvas.Restore();
    }
    
    private void DrawBarcodeCommand(TsplDrawCommand command, SKCanvas canvas)
    {
        var (x, y, height, showText, textAlign, rotation, narrow, content, barcodeFormat) = ParseBarcodeArguments(command);
        
        var barcodeBitMap = CreateBarcodeBitmap((int)height, barcodeFormat, content, narrow);
        canvas.Save();
        
        if (rotation > 0)
            canvas.RotateDegrees(rotation, x, y);
        
        if (showText)
            DrawBarcodeText(x, y, canvas, textAlign, content, barcodeBitMap);
        
        canvas.DrawBitmap(barcodeBitMap, x, y);
        canvas.Restore();
    }

    private (float x, float y, float height, bool showText, SKTextAlign textAlign, int rotation, float narrow, string content, BarcodeFormat barcodeFormat) ParseBarcodeArguments(TsplDrawCommand command)
    {
        RequireArguments(command, 7);
        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);
        var barcodeType = command.Arguments[2];
        var height = int.Parse(command.Arguments[3]);
        var (showText, textAlign) = int.Parse(command.Arguments[4]) switch
        {
            1 => (true, SKTextAlign.Left),
            2 => (true, SKTextAlign.Center),
            3 => (true, SKTextAlign.Right),
            _ => (false, SKTextAlign.Center),
        };
        var rotation = int.Parse(command.Arguments[5]);
        var narrow = int.Parse(command.Arguments[6]);
        var content = command.Arguments[^1];
        var barcodeFormat = barcodeType switch
        {
            "128" => BarcodeFormat.CODE_128,
            "39" => BarcodeFormat.CODE_39,
            "EAN13" => BarcodeFormat.EAN_13,
            "EAN8" => BarcodeFormat.EAN_8,
            _ => BarcodeFormat.CODE_128
        };

        return (x, y, height, showText, textAlign, rotation, narrow, content, barcodeFormat);
    }

    private SKBitmap CreateBarcodeBitmap(int height, BarcodeFormat barcodeFormat, string content, float narrow)
    {
        var writer = new BarcodeWriter<SKBitmap>
        {
            Format = barcodeFormat,
            Options = new EncodingOptions
            {
                Height = height,
                Margin = 1,
                PureBarcode = true
            },
            Renderer = new SKBitmapRenderer()
        };

        var naturalMatrix = writer.Encode(content);
        writer.Options.Width = (int)(naturalMatrix.Width * narrow);

        var barcodeBitMap = writer.Write(content);
        
        return barcodeBitMap;
    }

    private void DrawBarcodeText(float x, float y, SKCanvas canvas, SKTextAlign textAlign, string content, SKBitmap barcodeBitMap)
    {
        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true
        };

        using var font = new SKFont
        {
            Typeface = LabelTypeface,
            Size = 12
        };

        font.MeasureText(content, out var textBounds, paint);

        var textX = textAlign switch
        {
            SKTextAlign.Left => x,
            SKTextAlign.Right => x + barcodeBitMap.Width,
            SKTextAlign.Center => x + barcodeBitMap.Width / 2,
            _ => x
        };
        var textY = y + barcodeBitMap.Height + textBounds.Height;

        canvas.DrawText(content, textX, textY, textAlign, font, paint);
    }
    
    private void DrawBmpCommand(TsplDrawCommand command, SKCanvas canvas, Dictionary<string, string> images)
    {
        RequireArguments(command, 2);
        var imageName = command.Arguments[2];
        
        if (!images.TryGetValue(imageName, out var imageString)) return;

        var x = int.Parse(command.Arguments[0]);
        var y = int.Parse(command.Arguments[1]);

        using var bitmap = DecodeImage(imageName, imageString);
        
        canvas.DrawBitmap(bitmap, x, y);
    }

    private SKBitmap DecodeImage(string imageName, string image)
    {
        byte[] imageBytes;

        try
        {
            imageBytes = Convert.FromBase64String(image);
        }
        catch (System.FormatException ex)
        {
            throw new InvalidInputException($"Unable to parse Base64 string from {imageName}", ex);
        }

        try
        {
            return SKBitmap.Decode(imageBytes);
        }
        catch (ArgumentNullException ex)
        {
            throw new InvalidInputException($"Unable to decode {imageName}", ex);
        }
    }

    private void RequireArguments(TsplDrawCommand command, int highestIndex)
    {
        var minCount = ++highestIndex;
        if (command.Arguments.Count < minCount)
            throw new ArgumentException($"{command.Name} requires at least {minCount} arguments, got {command.Arguments.Count}");
    }
}
