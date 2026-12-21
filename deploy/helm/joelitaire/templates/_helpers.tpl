{{- define "joelitaire.name" -}}
{{- .Release.Name | trunc 48 | trimSuffix "-" -}}
{{- end -}}
{{- define "joelitaire.labels" -}}
app.kubernetes.io/name: joelitaire
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end -}}
