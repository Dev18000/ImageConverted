using System;
using OpenCvSharp;

/*
 * Image highlight extractor (OpenCvSharp)
 * --------------------------------------
 * Задача:
 *   Выделить на изображении очень светлые области (почти белые),
 *   превратить их в маску и визуализировать как красную заливку.
 *
 * Подходит для:
 *   - “меловых” рисунков на тёмном фоне;
 *   - бликов/пересветов и других почти белых пикселей;
 *   - быстрой подготовки бинарной маски под дальнейшую обработку.
 *
 * Зависимости (NuGet):
 *   OpenCvSharp4
 *   OpenCvSharp4.runtime.win
 *
 * Запуск:
 *   Положите входной файл рядом с исполняемым .exe (bin/Debug/...),
 *   укажите имя/расширение в inputPath и запустите.
 *
 * Настройки:
 *   - Порог в HSV (lower/upper) — подстраивайте под свои данные.
 *   - Контуры + заливка (DrawContours) здесь повторяют логику из исходного решения.
 *     Если вам не нужны контуры, можно сразу красить по маске `mask`.
 */

class Program
{
    static void Main()
    {
        // Вход/выход (если файл лежит рядом с exe, достаточно имени с расширением)
        string inputPath = "myImage.jpg";     // <-- укажи реальное имя файла
        string outputPath = "copy_myImage.jpg";

        // 1) Чтение изображения (BGR по умолчанию в OpenCV)
        Mat src = Cv2.ImRead(inputPath, ImreadModes.Color);
        if (src.Empty())
        {
            Console.WriteLine("Не удалось открыть изображение: " + inputPath);
            return;
        }

        // 2) Перевод в оттенки серого
        //    Идея: убрать цветовые колебания и оставить только яркость.
        using var gray = new Mat();
        Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);

        // 3) Возврат к 3 каналам (BGR), чтобы дальше спокойно конвертировать в HSV
        using var grayBgr = new Mat();
        Cv2.CvtColor(gray, grayBgr, ColorConversionCodes.GRAY2BGR);

        // 4) Перевод в HSV
        //    В HSV пороговать “почти белое” удобнее: низкая насыщенность (S) + высокая яркость (V).
        using var hsv = new Mat();
        Cv2.CvtColor(grayBgr, hsv, ColorConversionCodes.BGR2HSV);

        // 5) Диапазон “почти белое”
        //    H игнорируем (0..180), берём низкую S и высокую V.
        //    Подстройте при необходимости:
        //      - снизьте верхнюю границу S (напр. 40), если захватывает цветные участки;
        //      - поднимите нижнюю границу V (напр. 210..235), если много фона попадает.
        Scalar lower = new Scalar(0, 0, 200); // H, S, V
        Scalar upper = new Scalar(180, 60, 255);

        // 6) Бинарная маска (1 канал: 0/255)
        using var mask = new Mat();
        Cv2.InRange(hsv, lower, upper, mask);

        // 7) Поиск контуров по маске и заливка их на отдельном холсте
        //    Это повторяет исходную логику; можно убрать и красить прямо по `mask`.
        Cv2.FindContours(mask, out Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

        using var filledMask = new Mat(src.Size(), MatType.CV_8UC1, Scalar.Black);
        if (contours.Length > 0)
            Cv2.DrawContours(filledMask, contours, contourIdx: -1, color: Scalar.White, thickness: -1);

        // 8) Визуализация: новое изображение, где выделенные пиксели покрашены в красный (BGR: 0,0,255)
        using var result = new Mat(src.Size(), MatType.CV_8UC3, Scalar.Black);
        result.SetTo(new Scalar(0, 0, 255), filledMask);

        // 9) Показ/сохранение
        Cv2.ImShow("Highlights (red)", result);
        Cv2.ImWrite(outputPath, result);
        Console.WriteLine("Сохранено: " + outputPath);

        Cv2.WaitKey();
        Cv2.DestroyAllWindows();
    }
}
