# Zone and Baseline Risk refactor

Consolidated Zone scripts and metadata in the Dev Zone System and retired the unused Zone toast. The runtime scenario stages census data, initializes offset rectangular Zone geometry and committed baseline risk, and wires shared-pointer hover, tile inspection, and the risk overlay. Legacy scene events, HUD and risk script identities, and palette settings retain compatibility. Added regression coverage for readiness, geometry, population, mitigation, and presentation.
