{{- define "joelitaire.name" -}}
{{- .Release.Name | trunc 48 | trimSuffix "-" -}}
{{- end -}}
{{- define "joelitaire.labels" -}}
app.kubernetes.io/name: joelitaire
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end -}}

{{- define "joelitaire.ingressHost" -}}
{{- $host := required "ingress.host is required" .Values.ingress.host -}}
{{- if or (gt (len $host) 253) (not (regexMatch "^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?(\\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)+$" $host)) -}}
{{- fail "ingress.host must be a fully qualified DNS hostname without wildcards" -}}
{{- end -}}
{{- $host -}}
{{- end -}}
