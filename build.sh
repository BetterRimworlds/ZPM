#!/bin/bash

# Directory to monitor for changes
dir="./Source"
MOD=$(basename $PWD)

# Define the path to your solution file
solutionPath="Source/${MOD}.sln"

# Define an array of configurations
netframework_configurations=("v1.2" "v1.3" "v1.4" "v1.5" "v1.6")

dotnet restore "$solutionPath" || exit 1

function sync_mod() {
    # Copy over the mod directory.
    rsync -a ${MOD} /rimworld/1.2/Mods/

    # Copy over and reformat the README.
    cp README.md /rimworld/1.2/Mods/${MOD}
    unix2dos /rimworld/1.2/Mods/${MOD}/README.md

    rm -rf /rimworld/1.3/Mods/${MOD}
    rm -rf /rimworld/1.4/Mods/${MOD}
    rm -rf /rimworld/1.5/Mods/${MOD}
    rm -rf /rimworld/1.6/Mods/${MOD}
    rm -rf /rimworld/1.7-steam/Mods/${MOD}

    cp -af /rimworld/1.2/Mods/${MOD} /rimworld/1.3/Mods
    cp -af /rimworld/1.2/Mods/${MOD} /rimworld/1.4/Mods
    cp -af /rimworld/1.2/Mods/${MOD} /rimworld/1.5/Mods
    cp -af /rimworld/1.2/Mods/${MOD} /rimworld/1.6/Mods
    cp -af /rimworld/1.2/Mods/${MOD} /rimworld/1.7-steam/Mods
}

function build() {
    rm -rf /rimworld/1.2/Mods/${MOD}

    # Loop through each configuration and build it
    local pids=() pid failed=0
    for config in "${netframework_configurations[@]}"; do
        echo "Building for configuration: $config"
        dotnet build --no-restore "$solutionPath" --configuration "Release $config" &
        pids+=("$!")
    done

    for pid in "${pids[@]}"; do
        wait "$pid" || failed=1
    done
    if (( failed )); then
        echo "A .NET Framework build failed; skipping sync." >&2
        return 1
    fi

    dotnet build "$solutionPath" --configuration "Release v1.7" || return 1

    sync_mod

    echo "All builds completed!"
}

build
