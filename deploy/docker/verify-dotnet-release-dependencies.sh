#!/bin/sh
set -eu

publish_dir=$1
restricted_file=$(find "$publish_dir" -type f \
    \( -iname 'Microsoft.Data.SqlClient.SNI*.dll' \
    -o -iname 'Microsoft.Identity.Client.NativeInterop*.dll' \
    -o -iname 'Microsoft.Identity.Client.Broker*.dll' \
    -o -iname '*msalruntime*' \) -print -quit)
if [ -n "$restricted_file" ]; then
    echo "Restricted native dependency in Linux release: $restricted_file" >&2
    exit 1
fi

set -- "$publish_dir"/*.deps.json
if [ ! -f "$1" ]; then
    echo "Missing Linux release dependency manifest." >&2
    exit 1
fi

# The release manifest must also exclude the Windows transport and authentication broker packages.
if grep -Eiq 'Microsoft\.Data\.SqlClient\.SNI\.runtime/|Microsoft\.Identity\.Client\.(NativeInterop|Broker)/' "$@"; then
    echo 'Restricted SQL transport or authentication package in Linux release manifest.' >&2
    exit 1
fi
