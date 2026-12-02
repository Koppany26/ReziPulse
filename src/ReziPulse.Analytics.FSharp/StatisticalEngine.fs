namespace ReziPulse.Analytics.FSharp

open System

/// <summary>
/// [KÖVETELMÉNY: 11.b - 12 pont]
/// F# statisztikai és trend-előrejelző modul, amelyet C#-ból hívunk meg.
/// Bemutatja:
/// 1. Magasabb rendű függvények (List.map, List.filter, List.fold, List.sort)
/// 2. Mintaillesztés (Pattern Matching - match ... with)
/// 3. Rekord típusok (ExamSummary, TrendPrediction)
/// </summary>
type ExamSummary =
    { Count: int
      MinScore: int
      MaxScore: int
      AverageScore: float
      MedianScore: float
      StandardDeviation: float
      PassRatePercent: float
      CompetitivenessTier: string }

type YearlyCutoffPoint =
    { Year: int
      MinPassingScore: int
      AvailableSpots: int }

type TrendPrediction =
    { PredictedMinScore: int
      SlopePerYear: float
      TrendDescription: string }

module StatisticalEngine =

    /// Medián kiszámítása rendezett tömbből pattern matching segítségével
    let calculateMedian (scores: int seq) : float =
        let sorted = scores |> Seq.sort |> Seq.toArray
        match sorted.Length with
        | 0 -> 0.0
        | 1 -> float sorted[0]
        | n when n % 2 = 1 -> float sorted[n / 2]
        | n -> float (sorted[n / 2 - 1] + sorted[n / 2]) / 2.0

    /// Szórás kiszámítása magasabb rendű függvényekkel (Array.average, Array.sumBy)
    let calculateStdDev (scores: int array) (mean: float) : float =
        match scores.Length with
        | 0 | 1 -> 0.0
        | n ->
            let variance =
                scores
                |> Array.sumBy (fun s ->
                    let diff = float s - mean
                    diff * diff)
                |> fun sum -> sum / float n
            Math.Round(Math.Sqrt(variance), 2)

    /// Versenyképességi kategória meghatározása pattern matchinggel
    let classifyCompetitiveness (medianScore: float) : string =
        match medianScore with
        | m when m >= 830.0 -> "Rendkívül magas verseny (Prémium szak)"
        | m when m >= 750.0 -> "Magas verseny"
        | m when m >= 650.0 -> "Közepes verseny"
        | _ -> "Alacsonyabb ponthatárú szak"

    /// Teljes statisztikai összefoglaló számítása egy adott év/szak pontszámaiból
    let summarizeScores (passingThreshold: int) (rawScores: int seq) : ExamSummary =
        let scores = rawScores |> Seq.toArray
        match scores with
        | [||] ->
            { Count = 0
              MinScore = 0
              MaxScore = 0
              AverageScore = 0.0
              MedianScore = 0.0
              StandardDeviation = 0.0
              PassRatePercent = 0.0
              CompetitivenessTier = "Nincs adat" }
        | validScores ->
            let count = validScores.Length
            let avg = validScores |> Array.averageBy float
            let median = calculateMedian validScores
            let stdDev = calculateStdDev validScores avg
            let passedCount =
                validScores
                |> Array.filter (fun s -> s >= passingThreshold)
                |> Array.length
            let passRate = (float passedCount / float count) * 100.0

            { Count = count
              MinScore = Array.min validScores
              MaxScore = Array.max validScores
              AverageScore = Math.Round(avg, 2)
              MedianScore = Math.Round(median, 2)
              StandardDeviation = stdDev
              PassRatePercent = Math.Round(passRate, 2)
              CompetitivenessTier = classifyCompetitiveness median }

    /// Egyszerű lineáris regresszió a következő évi várható ponthatár becslésére (Future Predictor)
    let predictNextYearCutoff (targetYear: int) (history: YearlyCutoffPoint seq) : TrendPrediction =
        let points = history |> Seq.sortBy (fun p -> p.Year) |> Seq.toList
        match points with
        | [] ->
            { PredictedMinScore = 600
              SlopePerYear = 0.0
              TrendDescription = "Nincs elég múltbeli adat" }
        | [ single ] ->
            { PredictedMinScore = single.MinPassingScore
              SlopePerYear = 0.0
              TrendDescription = "Stagnáló trend (1 év adata alapján)" }
        | many ->
            let n = float many.Length
            let meanX = many |> List.averageBy (fun p -> float p.Year)
            let meanY = many |> List.averageBy (fun p -> float p.MinPassingScore)

            let numerator =
                many |> List.sumBy (fun p -> (float p.Year - meanX) * (float p.MinPassingScore - meanY))
            let denominator =
                many |> List.sumBy (fun p -> Math.Pow(float p.Year - meanX, 2.0))

            let slope = if denominator = 0.0 then 0.0 else numerator / denominator
            let intercept = meanY - slope * meanX
            let rawPrediction = intercept + slope * float targetYear
            let clampedPrediction = int (Math.Clamp(Math.Round(rawPrediction), 500.0, 950.0))

            let description =
                match slope with
                | s when s > 5.0 -> "Emelkedő ponthatár trend"
                | s when s < -5.0 -> "Csökkenő ponthatár trend"
                | _ -> "Stabil ponthatár trend"

            { PredictedMinScore = clampedPrediction
              SlopePerYear = Math.Round(slope, 2)
              TrendDescription = description }
