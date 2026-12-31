#!/bin/bash
set -eu
cd "$(dirname "$0")"
if [ ! -d src ]; then
 git clone --depth 1 --branch 9.0.1 --filter=blob:none --sparse https://github.com/projectchrono/chrono.git src
 (cd src && git sparse-checkout set src cmake && mkdir -p data && git apply ../Chrono.patch)
fi
test -d eigen-3.4.0 || curl -fsSL https://gitlab.com/libeigen/eigen/-/archive/3.4.0/eigen-3.4.0.tar.gz | tar xz
test -d tools || python3 -m pip install --target "$PWD/tools" cmake==3.31.10 ninja==1.13.2
source configure
grep -A4 'build .*dir/terrain/SCMTerrain.cpp.o:' build/build.ninja | grep -E '^  (FLAGS|INCLUDES|DEFINES)'|cut -d= -f2- |tr '\n' ' ' > flags
bash vehicle
clang++ $(cat flags) -c Soil.cpp -o Soil.o
python3 subset.py
bash finish
cp libRainSCM.dylib ../Assets/Plugins/macOS/
