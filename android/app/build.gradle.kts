plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

// Release signing: values come from ~/.gradle/gradle.properties or environment variables
// (NOOKPAD_STORE_FILE, NOOKPAD_STORE_PASSWORD, NOOKPAD_KEY_ALIAS, NOOKPAD_KEY_PASSWORD).
// Without them, release builds fall back to the debug key so the project still builds anywhere.
fun signingValue(name: String): String? =
    (project.findProperty(name) as String?) ?: System.getenv(name)

android {
    namespace = "my.nookpad.panel"
    compileSdk = 35

    defaultConfig {
        applicationId = "my.nookpad.panel"
        minSdk = 21 // Android 5.0; see CONTRIBUTING.md before changing it
        targetSdk = 35
        versionCode = 64
        versionName = "0.10.10"
        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
    }

    signingConfigs {
        val storeFile = signingValue("NOOKPAD_STORE_FILE")
        if (storeFile != null && file(storeFile).exists()) {
            create("release") {
                this.storeFile = file(storeFile)
                storePassword = signingValue("NOOKPAD_STORE_PASSWORD")
                keyAlias = signingValue("NOOKPAD_KEY_ALIAS")
                keyPassword = signingValue("NOOKPAD_KEY_PASSWORD")
            }
        }
    }

    buildTypes {
        release {
            isMinifyEnabled = false
            signingConfig = signingConfigs.findByName("release") ?: signingConfigs.getByName("debug")
        }
    }

    buildFeatures {
        buildConfig = true
    }

    // Two editions of one app (same id, key and versionCode, so either installs over the other): Google Play Protect
    // blocks an APK from a browser or chat app outright when it declares a notification listener, so "standard" (the
    // download) has none, and "full" (installed over USB, which Play Protect does not block) adds it for Phone bridge
    // notifications and the phone's music (src/full/AndroidManifest.xml). Day to day: ./gradlew installFullDebug.
    flavorDimensions += "edition"
    productFlavors {
        create("standard") {
            dimension = "edition"
            buildConfigField("boolean", "PHONE_BRIDGE_NOTIFICATIONS", "false")
            buildConfigField("String", "EDITION", "\"standard\"")
        }
        create("full") {
            dimension = "edition"
            isDefault = true // the variant Android Studio picks: the app as it always was
            buildConfigField("boolean", "PHONE_BRIDGE_NOTIFICATIONS", "true")
            buildConfigField("String", "EDITION", "\"full\"")
        }
    }

    lint {
        // Unsupported framework calls can crash old phones before the panel opens.
        fatal += "NewApi"
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions {
        jvmTarget = "17"
    }
}

// What Google Play Protect blocks outright in an app installed from the internet (its "enhanced fraud protection"):
// none of it may reach the standard edition's manifest, from our code or a library's.
val sideloadBlocked = listOf(
    "android.permission.RECEIVE_SMS", "android.permission.READ_SMS", "android.permission.RECEIVE_MMS",
    "android.permission.RECEIVE_WAP_PUSH", "android.permission.BIND_ACCESSIBILITY_SERVICE",
    "android.permission.BIND_NOTIFICATION_LISTENER_SERVICE",
)

abstract class CheckSideloadManifest : DefaultTask() {
    @get:InputFile @get:PathSensitive(PathSensitivity.NONE) abstract val manifest: RegularFileProperty
    @get:Input abstract val blocked: ListProperty<String>
    @get:OutputFile abstract val report: RegularFileProperty

    @TaskAction
    fun check() {
        val text = manifest.get().asFile.readText()
        val found = blocked.get().filter { text.contains("\"$it\"") }
        if (found.isNotEmpty()) throw GradleException("The standard edition's manifest declares ${found.joinToString()}: Play Protect blocks it when downloaded. Move it to src/full.")
        report.get().asFile.writeText("ok\n")
    }
}

androidComponents {
    onVariants(selector().withFlavor("edition" to "standard")) { variant ->
        val name = variant.name.replaceFirstChar { it.uppercase() }
        val check = tasks.register<CheckSideloadManifest>("check${name}SideloadManifest") {
            manifest.set(variant.artifacts.get(com.android.build.api.artifact.SingleArtifact.MERGED_MANIFEST))
            blocked.set(sideloadBlocked)
            report.set(layout.buildDirectory.file("intermediates/sideload_check/${variant.name}.txt"))
        }
        // every standard build is checked, not only CI's: an APK that Play Protect blocks must never be built at all
        tasks.matching { it.name in setOf("assemble$name", "bundle$name", "install$name") }.configureEach { dependsOn(check) }
    }
}

dependencies {
    implementation("androidx.webkit:webkit:1.12.1")
    androidTestImplementation("androidx.test:runner:1.6.2")
    androidTestImplementation("androidx.test.ext:junit:1.2.1")
    testImplementation("junit:junit:4.13.2")
    // android.jar's org.json is a stub on the JVM; the real one lets the unit tests build and read JSON
    testImplementation("org.json:json:20240303")
}
