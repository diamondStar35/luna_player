cmake_minimum_required(VERSION 3.20)
project(LunaQuickJS LANGUAGES C RC)

set(CMAKE_MSVC_RUNTIME_LIBRARY MultiThreaded)
add_subdirectory("${QUICKJS_SOURCE_DIR}" quickjs)

# Keep the upstream license in the standalone executable as a Windows resource.
set(license_rc "${CMAKE_CURRENT_BINARY_DIR}/license.rc")
file(WRITE "${license_rc}" "LICENSE RCDATA \"${QUICKJS_SOURCE_DIR}/LICENSE\"\n")
target_sources(qjs_exe PRIVATE "${license_rc}")
