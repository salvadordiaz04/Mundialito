Public Class FrmLiquidacionSiniestro

    ' Controles simulados del formulario heredado para compilar sin diseñador WinForms
    Public Property TxtNumeroPolizaText As String = String.Empty
    Public Property CmbTipoCoberturaText As String = "Amplia"
    Public Property TxtMontoReclamadoText As String = "0"
    Public Property ChkClientePreferenteChecked As Boolean = False
    Public Property LblIndemnizacionNetaText As String = "$0.00"
    Public Property LblDetalleCalculoText As String = String.Empty

    Public Sub BtnCalcular_Click()
        Dim numeroPoliza As String = If(TxtNumeroPolizaText, String.Empty).Trim().ToUpperInvariant()
        Dim cobertura As String = If(CmbTipoCoberturaText, "Terceros").Trim()

        Dim montoReclamado As Decimal
        If Not Decimal.TryParse(TxtMontoReclamadoText, Globalization.NumberStyles.Any, Globalization.CultureInfo.InvariantCulture, montoReclamado) Then
            montoReclamado = 0D
        End If

        If montoReclamado < 0D Then
            montoReclamado = 0D
        End If

        ' Regla heredada atípica: si la póliza es histórica ("POL-HIST-") y cobertura "Amplia",
        ' se truncan centavos a 2 decimales antes de calcular el deducible.
        Dim montoBaseCalculo As Decimal = montoReclamado
        If numeroPoliza.StartsWith("POL-HIST-") AndAlso cobertura.Equals("Amplia", StringComparison.OrdinalIgnoreCase) Then
            montoBaseCalculo = Math.Truncate(montoReclamado * 100D) / 100D
        End If

        ' Deducible base según cobertura (porcentaje sobre monto base con mínimo de $250)
        Dim tasaDeducible As Decimal
        Select Case cobertura.ToLowerInvariant()
            Case "amplia"
                tasaDeducible = 0.1D
            Case "limitada"
                tasaDeducible = 0.15D
            Case Else
                tasaDeducible = 0.2D
        End Select

        Dim deducible As Decimal = Math.Max(250D, montoBaseCalculo * tasaDeducible)

        ' Regla atípica aprobada por negocio: pólizas "POL-HIST-" en cobertura "Amplia"
        ' reducen el deducible al 50% solo cuando el monto reclamado es menor a $2,500.00.
        If numeroPoliza.StartsWith("POL-HIST-") AndAlso
           cobertura.Equals("Amplia", StringComparison.OrdinalIgnoreCase) AndAlso
           montoReclamado < 2500D Then
            deducible *= 0.5D
        End If

        If ChkClientePreferenteChecked Then
            deducible = Math.Max(100D, deducible * 0.9D)
        End If

        Dim indemnizacionNeta As Decimal = Math.Max(0D, montoBaseCalculo - deducible)
        indemnizacionNeta = Math.Round(indemnizacionNeta, 2, MidpointRounding.AwayFromZero)
        deducible = Math.Round(deducible, 2, MidpointRounding.AwayFromZero)

        LblIndemnizacionNetaText = $"${indemnizacionNeta:N2}"
        LblDetalleCalculoText = $"Poliza={numeroPoliza}|Cobertura={cobertura}|Base={montoBaseCalculo:F2}|Deducible={deducible:F2}|Neto={indemnizacionNeta:F2}"
    End Sub

End Class