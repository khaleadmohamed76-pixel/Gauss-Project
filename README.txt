Gaussian Elimination (REF / RREF) - Windows Forms (C#, .NET 8)

Run:
  1) Install .NET 8 SDK (Windows).
  2) Open a terminal in this folder and run:  dotnet run
     (or open GaussProject.csproj in Visual Studio 2022 and press F5)

Files:
  GaussEngine.cs     Fraction struct + Gauss/Gauss-Jordan algorithm that records every step
  MatrixRenderer.cs  Draws a step (highlights, pivot arrow); used on screen and in the PDF
  InputForm.cs       n, m, equations grid with validation (red cells, re-edit any equation)
  StepsForm.cs       Step-by-step viewer (Next/Previous, arrow keys) + PDF export
  Program.cs         Entry point
